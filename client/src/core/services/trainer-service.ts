import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { TrainerProfile } from '../../types/trainer';

// Trainer profiles. A trainer's listings are in ListingService, with the other listing calls
@Injectable({
  providedIn: 'root',
})
export class TrainerService {
  private http = inject(HttpClient);

  private readonly trainersUrl = environment.apiUrl + 'trainers/';

  // Anyone's public profile, no login needed. The username is case-insensitive.
  // 404 = no such trainer (errorInterceptor shows the not-found page)
  getProfile(username: string): Observable<TrainerProfile> {
    // encodeURIComponent: usernames may contain characters like "+" or "@"
    return this.http.get<TrainerProfile>(this.trainersUrl + encodeURIComponent(username));
  }
}
