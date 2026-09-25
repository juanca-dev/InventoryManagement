import { Component, ElementRef, HostListener, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterLinkActive, NavigationEnd } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { ProductService } from '../services/product.service';

type DropdownKey = 'inventario' | 'ventas' | 'administracion' | null;

/**
 * Barra de navegación principal. Agrupa las 9 pantallas del sistema en 3 menús
 * desplegables por ámbito (Inventario / Ventas / Administración), dejando como
 * accesos directos solo lo que un cajero usa constantemente: Venta (POS) y
 * Cierre de Caja.
 *
 * Los dropdowns se abren con CLIC (no hover) a propósito: en una tablet o
 * celular no existe el hover, y ese es justo el dispositivo que usa la cajera.
 */
@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  templateUrl: './navbar.component.html'
})
export class NavbarComponent implements OnInit, OnDestroy {
  lowStockCount = 0;
  mobileMenuOpen = false;
  openDropdown: DropdownKey = null;

  private routerSub?: Subscription;

  constructor(
    private router: Router,
    private elementRef: ElementRef,
    public authService: AuthService,
    private productService: ProductService
  ) {}

  ngOnInit(): void {
    this.refreshLowStockCount();

    // Close any open menu on navigation, and keep the low-stock badge current.
    this.routerSub = this.router.events.pipe(
      filter((e): e is NavigationEnd => e instanceof NavigationEnd)
    ).subscribe(() => {
      this.mobileMenuOpen = false;
      this.openDropdown = null;
      this.refreshLowStockCount();
    });
  }

  ngOnDestroy(): void {
    this.routerSub?.unsubscribe();
  }

  private refreshLowStockCount(): void {
    if (!this.authService.isAuthenticated()) return;
    // top=100 is just a practical cap; we only display the count, not the list, here.
    this.productService.getLowStock(100).subscribe(items => this.lowStockCount = items.length);
  }

  toggleMobileMenu(): void {
    this.mobileMenuOpen = !this.mobileMenuOpen;
    this.openDropdown = null;
  }

  toggleDropdown(key: DropdownKey, event: Event): void {
    event.stopPropagation(); // don't let the document-click listener close it immediately
    this.openDropdown = this.openDropdown === key ? null : key;
  }

  closeDropdown(): void {
    this.openDropdown = null;
  }

  // Click anywhere outside the navbar closes whichever dropdown is open.
  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.elementRef.nativeElement.contains(event.target)) {
      this.openDropdown = null;
    }
  }

  // Escape closes it too, for keyboard users.
  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.openDropdown = null;
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
