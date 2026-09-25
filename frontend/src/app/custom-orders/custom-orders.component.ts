import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { CatalogService } from '../services/catalog.service';
import { CustomOrder } from '../models/catalog.model';
import { environment } from '../../environments/environment';

@Component({
  selector: 'app-custom-orders',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './custom-orders.component.html'
})
export class CustomOrdersComponent implements OnInit {
  readonly apiOrigin = environment.apiUrl.replace(/\/api$/, '');
  readonly statuses = ['Pending', 'InProgress', 'Ready', 'Delivered', 'Cancelled'];

  orders: CustomOrder[] = [];
  filterStatus = '';
  loading = false;

  // "Gestionar pedido" modal state
  editingOrder: CustomOrder | null = null;
  editStatus = '';
  editPrice: number | null = null;
  editDueDate = ''; // datetime-local string, e.g. "2026-08-20T15:30"
  editNotes = '';
  saving = false;

  // Full-size image viewer (opened from within the manage modal)
  zoomedImageUrl: string | null = null;

  constructor(private catalogService: CatalogService, private router: Router) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.catalogService.getOrders(this.filterStatus || undefined).subscribe({
      next: (data) => { this.orders = data; this.loading = false; },
      error: () => this.loading = false
    });
  }

  statusLabel(status: string): string {
    const labels: Record<string, string> = {
      Pending: 'Pendiente',
      InProgress: 'En proceso',
      Ready: 'Listo',
      Delivered: 'Entregado',
      Cancelled: 'Cancelado'
    };
    return labels[status] ?? status;
  }

  // Digits-only phone, with Peru's country code, for a wa.me deep link.
  whatsappUrl(phone: string): string {
    const digits = phone.replace(/\D/g, '');
    return `https://wa.me/51${digits}`;
  }

  openEdit(order: CustomOrder): void {
    this.editingOrder = order;
    this.editStatus = order.status;
    this.editPrice = order.price ?? null;
    this.editDueDate = order.dueDate ? order.dueDate.substring(0, 16) : '';
    this.editNotes = order.staffNotes ?? '';
  }

  closeEdit(): void {
    this.editingOrder = null;
    this.zoomedImageUrl = null;
  }

  openZoom(url: string): void {
    this.zoomedImageUrl = url;
  }

  closeZoom(): void {
    this.zoomedImageUrl = null;
  }

  saveEdit(): void {
    if (!this.editingOrder) return;
    this.saving = true;
    this.catalogService.updateOrder(this.editingOrder.id, {
      status: this.editStatus,
      price: this.editPrice ?? undefined,
      dueDate: this.editDueDate ? new Date(this.editDueDate).toISOString() : undefined,
      staffNotes: this.editNotes || undefined
    }).subscribe({
      next: () => {
        this.saving = false;
        this.editingOrder = null;
        this.load();
      },
      error: () => this.saving = false
    });
  }

  // Sends this order straight to the till as a one-off charge (not tied to any
  // inventory product) — only makes sense once it's been quoted.
  chargeInPos(): void {
    if (!this.editingOrder || !this.editPrice) return;
    const description = `Detalle: ${this.editingOrder.occasion} — ${this.editingOrder.customerName}`;
    this.router.navigate(['/pos'], {
      queryParams: { customDescription: description, customAmount: this.editPrice }
    });
  }
}
