import { Component, OnInit, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ProductService } from '../services/product.service';
import { Product } from '../models/product.model';
import { ProductModalComponent } from './product-modal.component';
import { downloadBlob } from '../core/file-download.util';
import { todayLocal } from '../core/date.util';

@Component({
  selector: 'app-inventory-list',
  standalone: true,
  imports: [CommonModule, FormsModule, ProductModalComponent],
  templateUrl: './inventory-list.component.html'
})
export class InventoryListComponent implements OnInit {
  @ViewChild(ProductModalComponent) productModal!: ProductModalComponent;

  products: Product[] = [];
  totalCount = 0;
  page = 1;
  pageSize = 10;
  search = '';
  showInactive = false;
  category = '';
  categories: string[] = [];

  constructor(private productService: ProductService) {}

  ngOnInit(): void {
    this.load();
    this.productService.getCategories().subscribe(cats => this.categories = cats);
  }

  load(): void {
    this.productService.getProducts(this.page, this.pageSize, this.search, this.showInactive, this.category).subscribe(res => {
      this.products = res.items;
      this.totalCount = res.totalCount;
    });
  }

  onSearchChange(): void {
    this.page = 1;
    this.load();
  }

  onShowInactiveChange(): void {
    this.page = 1;
    this.load();
  }

  onCategoryChange(): void {
    this.page = 1;
    this.load();
  }

  totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  goToPage(p: number): void {
    if (p < 1 || p > this.totalPages()) return;
    this.page = p;
    this.load();
  }

  openNewProductModal(): void {
    this.productModal.open();
  }

  openEditModal(product: Product): void {
    this.productModal.openForEdit(product);
  }

  onProductSaved(): void {
    this.load();
    this.productService.getCategories().subscribe(cats => this.categories = cats);
  }

  toggleActive(product: Product): void {
    const action = product.isActive
      ? this.productService.deactivateProduct(product.id)
      : this.productService.reactivateProduct(product.id);

    action.subscribe(() => this.load());
  }

  // Highlights the expiration date when it's already past, or within a week.
  expirationClass(product: Product): string {
    if (!product.expirationDate) return '';
    const days = (new Date(product.expirationDate).getTime() - Date.now()) / 86400000;
    if (days < 0) return 'text-danger fw-bold';
    if (days <= 7) return 'text-danger';
    return '';
  }

  exportExcel(): void {
    this.productService.downloadInventoryExcel().subscribe(blob => {
      downloadBlob(blob, `Inventario_${todayLocal()}.xlsx`);
    });
  }
}
