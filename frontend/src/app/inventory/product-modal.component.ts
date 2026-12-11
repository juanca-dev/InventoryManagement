import { Component, EventEmitter, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ProductService } from '../services/product.service';
import { DEFAULT_CATEGORIES, Product } from '../models/product.model';

@Component({
  selector: 'app-product-modal',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './product-modal.component.html'
})
export class ProductModalComponent {
  @Output() saved = new EventEmitter<void>();
  @Output() closed = new EventEmitter<void>();

  visible = false;
  saving = false;
  errorMessage = '';
  categories: string[] = DEFAULT_CATEGORIES;

  // When set, the modal is in "edit" mode: Code becomes read-only and Save calls PUT.
  editingProduct: Product | null = null;

  form: FormGroup = this.fb.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    minimumStock: [0, [Validators.required, Validators.min(0)]],
    currentStock: [0, [Validators.required, Validators.min(0)]],
    price: [0, [Validators.required, Validators.min(0)]],
    costPrice: [null as number | null, Validators.min(0)],
    category: ['Otros', Validators.required],
    expirationDate: [null as string | null]
  });

  constructor(private fb: FormBuilder, private productService: ProductService) {
    // Merge whatever categories already exist in the DB into the dropdown, so a
    // custom category typed once shows up as an option next time too.
    this.productService.getCategories().subscribe(existing => {
      const merged = new Set([...DEFAULT_CATEGORIES, ...existing]);
      this.categories = Array.from(merged).sort();
    });
  }

  open(): void {
    this.editingProduct = null;
    this.form.reset({ code: '', name: '', minimumStock: 0, currentStock: 0, price: 0, costPrice: null, category: 'Otros', expirationDate: null });
    this.form.get('code')!.enable();
    this.errorMessage = '';
    this.visible = true;
  }

  openForEdit(product: Product): void {
    this.editingProduct = product;
    this.form.reset({
      code: product.code,
      name: product.name,
      minimumStock: product.minimumStock,
      currentStock: product.currentStock,
      price: product.price,
      costPrice: product.costPrice ?? null,
      category: product.category || 'Otros',
      expirationDate: product.expirationDate
    });
    // Code is the historical lookup key for past movements — keep it fixed while editing.
    this.form.get('code')!.disable();
    this.errorMessage = '';
    this.visible = true;
  }

  get estimatedMargin(): { amount: number; percent: number } | null {
    const price = Number(this.form.get('price')?.value);
    const costRaw = this.form.get('costPrice')?.value;
    if (costRaw === null || costRaw === '' || costRaw === undefined) return null;
    const cost = Number(costRaw);
    if (Number.isNaN(price) || Number.isNaN(cost) || price <= 0) return null;
    const amount = price - cost;
    const percent = (amount / price) * 100;
    return { amount, percent };
  }

  close(): void {
    this.visible = false;
    this.closed.emit();
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    this.errorMessage = '';

    // Empty string date input → null (no expiration set), not an invalid date.
    const raw = this.form.getRawValue();
    const payload = {
      ...raw,
      costPrice: raw.costPrice === '' || raw.costPrice === null ? null : Number(raw.costPrice),
      expirationDate: raw.expirationDate || null
    };

    const request = this.editingProduct
      ? this.productService.updateProduct(this.editingProduct.id, payload)
      : this.productService.createProduct(payload);

    request.subscribe({
      next: () => {
        this.saving = false;
        this.visible = false;
        this.saved.emit();
      },
      error: (err) => {
        this.saving = false;
        this.errorMessage = err?.error?.message || 'No se pudo guardar el producto.';
      }
    });
  }
}
