import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AccountService } from '../../../core/services/account-service';
import { ListingService } from '../../../core/services/listing-service';
import { icons } from '../../../shared/icons';
import { ListingFilterValues } from '../../../types/listing';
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
}
