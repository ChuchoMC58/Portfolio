import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../environment';

export interface PortfolioData {
  id: string;
  content: string;
  category: string;
  metadata: Record<string, string>;
}

export interface QueryRequest {
  query: string;
  topK: number;
}

export interface PortfolioMatch {
  id: string;
  content: string;
  category: string;
  score: number;
  metadata: Record<string, string>;
}

export interface QueryResponse {
  answer: string;
  matches: PortfolioMatch[];
}

@Injectable({
  providedIn: 'root'
})
export class KnowledgeService {
  private http = inject(HttpClient);
  private apiUrl = environment.apiUrl;

  queryKnowledge(query: string, topK: number = 3): Observable<QueryResponse> {

    return this.http.post<QueryResponse>(`${this.apiUrl}/api/knowledge/query`, {
      query,
      topK
    });
  }

  upsertData(data: PortfolioData): Observable<any> {
    return this.http.post(`${this.apiUrl}/api/knowledge/upsert`, data);
  }

  upsertBatch(dataList: PortfolioData[]): Observable<any> {
    return this.http.post(`${this.apiUrl}/api/knowledge/upsert-batch`, dataList);
  }

  deleteData(id: string): Observable<any> {
    return this.http.delete(`${this.apiUrl}/api/knowledge/${id}`);
  }
}
