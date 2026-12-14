import { Directive, effect, inject, input, TemplateRef, ViewContainerRef } from '@angular/core';
import { AuthService } from '../auth/auth.service';

@Directive({
  selector: '[hasPermission]',
  standalone: true
})
export class HasPermissionDirective {
  private auth = inject(AuthService);
  private tpl = inject(TemplateRef<unknown>);
  private vcr = inject(ViewContainerRef);

  hasPermission = input.required<string>();

  constructor() {
    effect(() => {
      const perm = this.hasPermission();
      const allowed = this.auth.has(perm);
      this.vcr.clear();
      if (allowed) {
        this.vcr.createEmbeddedView(this.tpl);
      }
    });
  }
}
