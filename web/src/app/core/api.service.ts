import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { normalizeChatResponse } from './chat-response';
import { CatalogDocument, ChatRequest, ChatResponse, SessionRequest, SessionResponse } from './models';

/** Cliente HTTP fino; URLs relativas são encaminhadas pelo proxy do dev-server para a API (.NET, porta 5086). */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  createDemoSession(passcode: string): Observable<SessionResponse> {
    const body: SessionRequest = { passcode };
    return this.http.post<SessionResponse>('/api/session/demo', body);
  }

  getCatalog(): Observable<CatalogDocument[]> {
    return this.http.get<CatalogDocument[]>('/api/catalog').pipe(
      map((docs) =>
        (Array.isArray(docs) ? docs : []).map((d) => ({
          ...d,
          sections: Array.isArray(d.sections) ? d.sections : [],
        })),
      ),
    );
  }

  chat(message: string): Observable<ChatResponse> {
    const body: ChatRequest = { message };
    return this.http.post<unknown>('/api/chat', body).pipe(map(normalizeChatResponse));
  }
}
