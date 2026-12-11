import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { debounceTime, distinctUntilChanged, switchMap } from 'rxjs';
import { ProductService } from '../services/product.service';
import { MovementService } from '../services/movement.service';
import { Product } from '../models/product.model';
import { MovementDetailCreate } from '../models/movement.model';
import { todayLocal } from '../core/date.util';

@Component({
  selector: 'app-movement-wizard',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './movement-wizard.component.html'
})
export class MovementWizardComponent {
  step = 1;

  headerForm: FormGroup = this.fb.group({
    movementType: ['Entry', Validators.required],
    date: [todayLocal(), Validators.required],
    observation: ['']
  });

  detailForm: FormGroup = this.fb.group({
    search: [''],
    productId: [null, Validators.required],
    quantity: [1, [Validators.required, Validators.min(1)]]
  });

  searchResults: Product[] = [];
  details: MovementDetailCreate[] = [];
  selectedProduct: Product | null = null;

  saving = false;
  errorMessage = '';
  successMessage = '';

  constructor(
    private fb: FormBuilder,
    private productService: ProductService,
    private movementService: MovementService
  ) {
    this.detailForm.get('search')!.valueChanges.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      switchMap(term => this.productService.search(term || ''))
    ).subscribe(results => this.searchResults = results);
  }

  goToStep2(): void {
    if (this.headerForm.invalid) {
      this.headerForm.markAllAsTouched();
      return;
    }
    this.step = 2;
  }

  backToStep1(): void {
    this.step = 1;
  }

  selectProduct(product: Product): void {
    this.selectedProduct = product;
    this.detailForm.patchValue({
      productId: product.id,
      search: `${product.code} - ${product.name}`
    });
    this.searchResults = [];
  }

  addProduct(): void {
    if (this.detailForm.get('productId')!.invalid || this.detailForm.get('quantity')!.invalid || !this.selectedProduct) {
      this.detailForm.markAllAsTouched();
      return;
    }

    const quantity = this.detailForm.value.quantity;
    this.details.push({
      productId: this.selectedProduct.id,
      productCode: this.selectedProduct.code,
      productName: this.selectedProduct.name,
      quantity
    });

    this.selectedProduct = null;
    this.detailForm.reset({ search: '', productId: null, quantity: 1 });
  }

  removeDetail(index: number): void {
    this.details.splice(index, 1);
  }

  save(): void {
    if (!this.details.length) {
      this.errorMessage = 'Agrega al menos un producto antes de guardar.';
      return;
    }

    this.saving = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.movementService.createMovement({
      movementType: this.headerForm.value.movementType,
      date: this.headerForm.value.date,
      observation: this.headerForm.value.observation,
      details: this.details.map(d => ({ productId: d.productId, quantity: d.quantity }))
    }).subscribe({
      next: () => {
        this.saving = false;
        this.successMessage = 'Movimiento registrado correctamente.';
        this.details = [];
        this.step = 1;
        this.headerForm.reset({ movementType: 'Entry', date: todayLocal(), observation: '' });
      },
      error: (err) => {
        this.saving = false;
        this.errorMessage = err?.error?.message || 'Ocurrió un error al guardar el movimiento.';
      }
    });
  }
}
