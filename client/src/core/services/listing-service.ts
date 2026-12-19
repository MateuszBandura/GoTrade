import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { CreateListing, Listing } from '../../types/listing';

// The logged-in trainer's own listings. Who "me" is comes from the token (jwtInterceptor adds it),
// never from the URL or the body
@Injectable({
  providedIn: 'root',
})
export class ListingService {
  private http = inject(HttpClient);

  private readonly myListingsUrl = environment.apiUrl + 'trainers/me/listings';

  // 201 with the new listing (names and sprite already joined in), or 400 with field errors
  create(listing: CreateListing): Observable<Listing> {
    return this.http.post<Listing>(this.myListingsUrl, listing);
  }
}
