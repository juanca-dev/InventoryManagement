import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { CustomerService } from '../services/customer.service';
import { Customer, CustomerTransaction } from '../models/customer.model';

@Component({
  selector: 'app-customers',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './customers.component.html'
})
export class CustomersComponent implements OnInit {
  customers: Customer[] = [];
  search = '';

  errorMessage = '';
  successMessage = '';

  // New customer modal
  showNewModal = false;
  savingNew = false;
  newForm: FormGroup = this.fb.group({
    fullName: ['', Validators.required],
    phone: ['']
  });

  // Ledger / payment modal
  selectedCustomer: Customer | null = null;
  transactions: CustomerTransaction[] = [];
  paymentForm: FormGroup = this.fb.group({
    amount: [0, [Validators.required, Validators.min(0.01)]],
    note: ['']
  });
  savingPayment = false;

  constructor(private customerService: CustomerService, private fb: FormBuilder) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.customerService.getCustomers(this.search).subscribe(data => this.customers = data);
  }

  onSearchChange(): void {
    this.load();
  }

  get totalOwed(): number {
    return this.customers.reduce((sum, c) => sum + c.balance, 0);
  }

  openNewModal(): void {
    this.newForm.reset({ fullName: '', phone: '' });
    this.errorMessage = '';
    this.showNewModal = true;
  }

  closeNewModal(): void {
    this.showNewModal = false;
  }

  createCustomer(): void {
    if (this.newForm.invalid) {
      this.newForm.markAllAsTouched();
      return;
    }
    this.savingNew = true;
    this.errorMessage = '';

    this.customerService.createCustomer(this.newForm.value).subscribe({
      next: () => {
        this.savingNew = false;
        this.showNewModal = false;
        this.load();
      },
      error: (err) => {
        this.savingNew = false;
        this.errorMessage = err?.error?.message || 'No se pudo crear el cliente.';
      }
    });
  }

  openLedger(customer: Customer): void {
    this.selectedCustomer = customer;
    this.paymentForm.reset({ amount: 0, note: '' });
    this.errorMessage = '';
    this.successMessage = '';
    this.customerService.getTransactions(customer.id).subscribe(data => this.transactions = data);
  }

  closeLedger(): void {
    this.selectedCustomer = null;
    this.transactions = [];
  }

  registerPayment(): void {
    if (!this.selectedCustomer || this.paymentForm.invalid) {
      this.paymentForm.markAllAsTouched();
      return;
    }

    this.savingPayment = true;
    this.errorMessage = '';

    this.customerService.registerPayment(this.selectedCustomer.id, this.paymentForm.value).subscribe({
      next: (updated) => {
        this.savingPayment = false;
        this.successMessage = 'Pago registrado.';
        this.selectedCustomer = updated;
        this.paymentForm.reset({ amount: 0, note: '' });
        this.customerService.getTransactions(updated.id).subscribe(data => this.transactions = data);
        this.load();
      },
      error: (err) => {
        this.savingPayment = false;
        this.errorMessage = err?.error?.message || 'No se pudo registrar el pago.';
      }
    });
  }
}
