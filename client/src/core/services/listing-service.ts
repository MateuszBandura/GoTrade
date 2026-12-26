import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  CreateListing,
  EditableListingStatus,
  Listing,
  ListingFilterValues,
} from '../../types/listing';

// Listings: the public list, and the logged-in trainer's own ones.
// Who "me" is comes from the token (jwtInterceptor adds it), never from the URL or the body
@Injectable({
  providedIn: 'root',
})
export class ListingService {
  private http = inject(HttpClient);

  private readonly listingsUrl = environment.apiUrl + 'listings';
  private readonly myListingsUrl = environment.apiUrl + 'trainers/me/listings';

  // Active listings of OTHER trainers matching the filters, newest first.
  // A guest gets everyone's. Logged in, the token leaves our own out (they're in getMine)
  getOthers(filters: ListingFilterValues): Observable<Listing[]> {
    // HttpParams instead of building the query by hand: it encodes the values.
    // Immutable - every set / append returns a new object. A filter that is off isn't sent
    let params = new HttpParams();
    if (filters.kind) params = params.set('kind', filters.kind);
    if (filters.shiny) params = params.set('shiny', true);
    if (filters.costume) params = params.set('costume', true);
    if (filters.background) params = params.set('background', true);
    // append, not set: the API reads a repeated max as "any of these"
    for (const max of filters.max) params = params.append('max', max);
    if (filters.dexNumber !== null) params = params.set('dexNumber', filters.dexNumber);
    return this.http.get<Listing[]>(this.listingsUrl, { params });
  }

  // One trainer's Active listings, newest first - for their profile. No login needed.
  // [] = no listings; 404 = no such trainer (errorInterceptor shows the not-found page)
  getOfTrainer(username: string): Observable<Listing[]> {
    // encodeURIComponent: usernames may contain characters like "+" or "@"
    return this.http.get<Listing[]>(
      `${environment.apiUrl}trainers/${encodeURIComponent(username)}/listings`,
    );
  }

  // Our Active and Paused listings, newest first
  getMine(): Observable<Listing[]> {
    return this.http.get<Listing[]>(this.myListingsUrl);
  }

  // 201 with the new listing (names and sprite already joined in), or 400 with field errors
  create(listing: CreateListing): Observable<Listing> {
    return this.http.post<Listing>(this.myListingsUrl, listing);
  }

  // Pause (hidden from the public list, still ours) or resume. 204; 404 = not ours or already removed
  setStatus(id: number, status: EditableListingStatus): Observable<void> {
    return this.http.patch<void>(`${this.myListingsUrl}/${id}`, { status });
  }

  // Soft delete on the server (status Removed). 204; 404 = not ours or already removed
  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.myListingsUrl}/${id}`);
  }
}
