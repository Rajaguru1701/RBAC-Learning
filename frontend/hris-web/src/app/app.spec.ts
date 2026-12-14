import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { permissionGuard } from './core/guards/permission.guard';
import { App } from './app';

describe('App & RBAC Guards', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            isAuthenticated: () => true,
            has: (p: string) => p === 'employee.view-own'
          }
        }
      ]
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('permissionGuard should redirect to /forbidden when permission is missing', () => {
    const router = TestBed.inject(Router);
    const guard = permissionGuard('employee.view');
    const result = TestBed.runInInjectionContext(() => guard({} as never, {} as never));
    expect(result instanceof UrlTree).toBe(true);
    expect(router.serializeUrl(result as UrlTree)).toBe('/forbidden');
  });
});
