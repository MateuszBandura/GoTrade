import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ToastrService } from 'ngx-toastr';
import { firstValueFrom, Observable } from 'rxjs';
import { AccountService } from '../../../core/services/account-service';
import { ListingService } from '../../../core/services/listing-service';
import { icons } from '../../../shared/icons';
import { EditableListingStatus, Listing, ListingFilterValues } from '../../../types/listing';
import { ListingCard } from '../listing-card/listing-card';
import { filtersFromQuery, filtersToQuery, isFiltered } from '../listing-filters/filters-query';
import { ListingFilters } from '../listing-filters/listing-filters';

// /listings - one page for everything about listings: "Moje ogłoszenia" (logged in only)
// and the other trainers' listings with filters. Both sections can be collapsed.
@Component({
  selector: 'app-listings-page',
  imports: [ListingCard, ListingFilters, RouterLink],
  templateUrl: './listings-page.html',
  styleUrl: './listings-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ListingsPage {
  private accountService = inject(AccountService);
  private listingService = inject(ListingService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private toastr = inject(ToastrService);

  protected readonly icons = icons;

  // The username, not the whole user: every token refresh puts a NEW user object into
  // currentUser, while the username stays the same. A computed only notifies when its value
  // changes, so the resources below don't refetch on each refresh - only on login / logout
  protected readonly username = computed(() => this.accountService.currentUser()?.username ?? null);

  // The filters live in the URL, not in a signal of our own: a reload keeps them, coming back
  // from /listings/new keeps them, and a link can point straight at "shiny Pikachu on offer".
  // requireSync: queryParamMap has a value at once
  private readonly queryParams = toSignal(this.route.queryParamMap, { requireSync: true });
  protected readonly filters = computed(() => filtersFromQuery(this.queryParams()));
  protected readonly filtered = computed(() => isFiltered(this.filters()));

  // params -> undefined = idle: a guest has no "my listings", so no request is made at all
  protected readonly mine = rxResource({
    params: () => this.username() ?? undefined,
    stream: () => this.listingService.getMine(),
    defaultValue: [],
  });

  // username is in params although stream doesn't use it: logging in or out changes
  // which listings are "others'" (the token decides that on the server), so refetch then
  protected readonly others = rxResource({
    params: () => ({ filters: this.filters(), username: this.username() }),
    stream: ({ params }) => this.listingService.getOthers(params.filters),
    defaultValue: [],
  });

  // Ids of our listings with a pause / resume / remove request in flight. A new Set on every
  // change: a signal only notifies when it gets a new value, and add() on the old one isn't that
  protected readonly busyIds = signal<ReadonlySet<number>>(new Set());

  // The listing the confirmation dialog asks about
  protected readonly toRemove = signal<Listing | null>(null);
  private readonly removeDialog = viewChild.required<ElementRef<HTMLDialogElement>>('removeDialog');
  // Where the focus goes after a removal - see confirmRemove
  private readonly mineSummary = viewChild<ElementRef<HTMLElement>>('mineSummary');

  // The filter bar only reports; the URL change is what refetches (queryParams -> filters -> params).
  // replaceUrl: a click is a tweak, not a new page - otherwise Back would undo filter clicks one
  // by one before leaving the page
  protected setFilters(filters: ListingFilterValues) {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: filtersToQuery(filters),
      replaceUrl: true,
    });
  }

  protected async setStatus(listing: Listing, status: EditableListingStatus) {
    if (!(await this.send(listing.id, this.listingService.setStatus(listing.id, status)))) return;
    this.toastr.success(
      status === 'Paused'
        ? `Wstrzymano: ${listing.pokemonName}. Inni go nie widzą.`
        : `Wznowiono: ${listing.pokemonName}`,
    );
    // A reload is running (another card hit a 404 meanwhile): it brings the server's state
    // anyway, and writing the value now would cancel it
    if (this.mine.isLoading()) return;

    // Updated here instead of mine.reload(): no spinner flash, the other cards stay where they
    // are. A NEW object for the changed listing - the OnPush card only sees a new input reference
    this.mine.value.update((list) => list.map((l) => (l.id === listing.id ? { ...l, status } : l)));
  }

  // No confirmation for pausing - that one is a click away from undone. Removing is not
  protected askRemove(listing: Listing) {
    this.toRemove.set(listing);
    this.removeDialog().nativeElement.showModal();
  }

  protected async confirmRemove() {
    const listing = this.toRemove();
    if (!listing) return;
    // Closing gives the focus back to the card's "Usuń" button, which shows the busy state
    this.removeDialog().nativeElement.close();

    if (!(await this.send(listing.id, this.listingService.remove(listing.id)))) return;

    // The focused "Usuń" button disappears with its card, and the browser would drop the focus
    // to <body> - a keyboard user would start over from the top of the page. The section's
    // <summary> is focusable by itself. The toast (role="alert") announces what happened
    this.mineSummary()?.nativeElement.focus();
    this.toastr.success(`Usunięto ogłoszenie: ${listing.pokemonName}`);
    // See setStatus: a running reload must not be cancelled by a local write
    if (this.mine.isLoading()) return;
    this.mine.value.update((list) => list.filter((l) => l.id !== listing.id));
  }

  // Runs one request for one card, with that card busy meanwhile. true = it went through.
  // Errors: errorInterceptor has already reacted to 0 / 401 / 500. A 404 is left to us
  // (see errorInterceptor): the listing is no longer ours to change - removed in another tab,
  // say - so our list is stale; fetch the server's version
  private async send(id: number, request: Observable<void>): Promise<boolean> {
    if (this.busyIds().has(id)) return false;
    this.busyIds.update((ids) => new Set(ids).add(id));
    try {
      await firstValueFrom(request);
      return true;
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) {
        this.toastr.warning('To ogłoszenie zostało już usunięte');
        // The reload swaps the list for a spinner, taking the focused button with it
        this.mineSummary()?.nativeElement.focus();
        this.mine.reload();
      }
      return false;
    } finally {
      this.busyIds.update((ids) => {
        const next = new Set(ids);
        next.delete(id);
        return next;
      });
    }
  }
}
