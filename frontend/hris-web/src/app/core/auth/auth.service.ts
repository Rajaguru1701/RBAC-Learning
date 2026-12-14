import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, Observable, of, switchMap, tap } from 'rxjs';
import { Me } from '../models/hris.models';
import { TokenStore } from './token.store';

interface LoginResponse {
  accessToken: string;
  expiresAt: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private tokenStore = inject(TokenStore);

  private _me = signal<Me | null>(null);
  me = this._me.asReadonly();

  load(): Observable<Me | null> {
    if (!this.tokenStore.get()) {
      this._me.set(null);
      return of(null);
    }

    return this.http.get<Me>('/api/auth/me').pipe(
      tap(m => this._me.set(m)),
      catchError(() => {
        this.tokenStore.clear();
        this._me.set(null);
        return of(null);
      })
    );
  }

  login(email: string, password: string): Observable<Me | null> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      tap(res => this.tokenStore.set(res.accessToken)),
      switchMap(() => this.load())
    );
  }

  logout(): void {
    this.tokenStore.clear();
    this._me.set(null);
    this.router.navigate(['/login']);
  }

  isAuthenticated(): boolean {
    return this._me() !== null;
  }

  has(permission: string): boolean {
    return this._me()?.permissions.includes(permission) ?? false;
  }

  hasAny(perms: string[]): boolean {
    return perms.some(p => this.has(p));
  }
}
