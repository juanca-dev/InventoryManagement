import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SaleService } from '../services/sale.service';
import { ProductSalesReport } from '../models/sale.model';

@Component({
  selector: 'app-top-products',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './top-products.component.html'
})
export class TopProductsComponent implements OnInit {
  products: ProductSalesReport[] = [];
  order: 'desc' | 'asc' = 'desc';
  top = 10;

  // Empty = all-time
  startDate = '';
  endDate = '';

  loading = false;

  constructor(private saleService: SaleService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.saleService.getTopProducts(
      this.startDate || undefined,
      this.endDate || undefined,
      this.top,
      this.order
    ).subscribe({
      next: (data) => {
        this.products = data;
        this.loading = false;
      },
      error: () => this.loading = false
    });
  }

  setOrder(order: 'desc' | 'asc'): void {
    this.order = order;
    this.load();
  }

  get maxQuantity(): number {
    return Math.max(1, ...this.products.map(p => p.quantitySold));
  }

  // Relative bar width so the table doubles as a quick visual comparison.
  barWidth(product: ProductSalesReport): number {
    return Math.round((product.quantitySold / this.maxQuantity) * 100);
  }
}
