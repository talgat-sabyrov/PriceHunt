import { Injectable, OnDestroy } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, ISubscription, LogLevel } from '@microsoft/signalr';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { SearchRequest, SearchUpdate } from './models';

@Injectable({ providedIn: 'root' })
export class SearchService implements OnDestroy {
  private connection: HubConnection = new HubConnectionBuilder()
    .withUrl(`${environment.apiUrl}/hubs/search`)
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();

  private starting?: Promise<void>;

  /**
   * Unsubscribing cancels the stream on the server, which cancels the supplier calls.
   */
  search(request: SearchRequest): Observable<SearchUpdate> {
    return new Observable<SearchUpdate>(subscriber => {
      let stream: ISubscription<SearchUpdate> | undefined;
      let closed = false;

      this.ensureConnected()
        .then(() => {
          if (closed) return;
          stream = this.connection.stream<SearchUpdate>('Search', request).subscribe({
            next: value => subscriber.next(value),
            error: err => subscriber.error(err),
            complete: () => subscriber.complete(),
          });
        })
        .catch(err => subscriber.error(err));

      return () => {
        closed = true;
        stream?.dispose();
      };
    });
  }

  ngOnDestroy(): void {
    this.connection.stop();
  }

  private ensureConnected(): Promise<void> {
    if (this.connection.state === HubConnectionState.Connected) {
      return Promise.resolve();
    }
    if (this.connection.state === HubConnectionState.Disconnected) {
      this.starting = this.connection.start().finally(() => (this.starting = undefined));
    }
    return this.starting ?? Promise.reject(new Error('Connection to the server was lost, try again in a moment.'));
  }
}
