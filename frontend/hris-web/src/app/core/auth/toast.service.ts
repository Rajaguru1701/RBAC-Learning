import { Injectable, signal } from '@angular/core';

export interface ToastMessage {
  id: number;
  type: 'error' | 'success' | 'info';
  text: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private _messages = signal<ToastMessage[]>([]);
  messages = this._messages.asReadonly();
  private nextId = 1;

  error(text: string): void {
    this.push('error', text);
  }

  success(text: string): void {
    this.push('success', text);
  }

  info(text: string): void {
    this.push('info', text);
  }

  dismiss(id: number): void {
    this._messages.update(list => list.filter(m => m.id !== id));
  }

  private push(type: ToastMessage['type'], text: string): void {
    const id = this.nextId++;
    this._messages.update(list => [...list, { id, type, text }]);
    setTimeout(() => this.dismiss(id), 4500);
  }
}
