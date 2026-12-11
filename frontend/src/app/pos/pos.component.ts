import { Component, ElementRef, ViewChild, AfterViewInit, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ProductService } from '../services/product.service';
import { SaleService } from '../services/sale.service';
import { CustomerService } from '../services/customer.service';
import { Product } from '../models/product.model';
import { CartLine, PaymentDetail, PaymentMethod, SaleReceipt } from '../models/sale.model';
import { Customer } from '../models/customer.model';
import { ReceiptTicketComponent } from '../receipt-ticket/receipt-ticket.component';
import { buildTicketWhatsappUrl } from '../core/whatsapp-ticket.util';

type PosStep = 'cart' | 'payment' | 'receipt';

@Component({
  selector: 'app-pos',
  standalone: true,
  imports: [CommonModule, FormsModule, ReceiptTicketComponent],
  templateUrl: './pos.component.html'
})
export class PosComponent implements OnInit, AfterViewInit {
  @ViewChild('scanInput') scanInput!: ElementRef<HTMLInputElement>;

  step: PosStep = 'cart';

  searchTerm = '';
  matches: Product[] = [];
  cart: CartLine[] = [];

  // Payment step: starts with a single cash line pre-filled with the exact total
  // (the common case — customer pays exact change). The cashier edits the amount
  // to whatever cash was actually handed over, or adds more lines for a split payment.
  payments: PaymentDetail[] = [];
  readonly paymentMethods: PaymentMethod[] = ['Efectivo', 'Tarjeta', 'Yape', 'Plin', 'Fiado'];
  readonly quickCashAmounts = [10, 20, 50, 100];
  customers: Customer[] = [];

  errorMessage = '';
  charging = false;
  lastReceipt: SaleReceipt | null = null;

  constructor(
    private productService: ProductService,
    private saleService: SaleService,
    private customerService: CustomerService,
    private route: ActivatedRoute,
    private router: Router
  ) {}

  ngOnInit(): void {
    // Arrived here from "Cargar a Venta POS" on a Personalized Details order —
    // pre-load it as a custom (non-inventory) cart line so the cashier can
    // collect payment through the normal checkout flow.
    const params = this.route.snapshot.queryParamMap;
    const description = params.get('customDescription');
    const amountStr = params.get('customAmount');
    const amount = amountStr ? Number(amountStr) : NaN;

    if (description && !isNaN(amount) && amount > 0) {
      this.cart.push({
        isCustom: true,
        code: 'PERSONALIZADO',
        name: description,
        unitPrice: amount,
        availableStock: Infinity, // a service line — not capped by any stock count
        quantity: 1
      });
      // Clear the query params so refreshing the page doesn't re-add the line.
      this.router.navigate([], { queryParams: {}, replaceUrl: true });
    }
  }

  ngAfterViewInit(): void {
    this.focusScanInput();
  }

  focusScanInput(): void {
    setTimeout(() => this.scanInput?.nativeElement.focus(), 0);
  }

  // Triggered on Enter — works both for manual typing and USB barcode scanners
  // (scanners emulate a keyboard and send Enter automatically after the code).
  onScanEnter(): void {
    const term = this.searchTerm.trim();
    if (!term) return;

    this.productService.search(term).subscribe(results => {
      if (results.length === 1) {
        this.addToCart(results[0]);
        this.searchTerm = '';
        this.matches = [];
        this.focusScanInput();
      } else {
        // Multiple matches (typed a partial name): show the list so the cashier can pick.
        this.matches = results;
      }
    });
  }

  onSearchInput(): void {
    const term = this.searchTerm.trim();
    if (term.length < 2) {
      this.matches = [];
      return;
    }
    this.productService.search(term).subscribe(results => this.matches = results);
  }

  addToCart(product: Product): void {
    if (product.currentStock <= 0) {
      this.errorMessage = `${product.name} no tiene stock disponible.`;
      return;
    }
    this.errorMessage = '';

    const existing = this.cart.find(c => c.productId === product.id);
    if (existing) {
      if (existing.quantity + 1 > product.currentStock) {
        this.errorMessage = `Solo hay ${product.currentStock} unidades de ${product.name} en stock.`;
        return;
      }
      existing.quantity++;
    } else {
      this.cart.push({
        productId: product.id,
        code: product.code,
        name: product.name,
        unitPrice: product.price,
        availableStock: product.currentStock,
        quantity: 1
      });
    }

    this.searchTerm = '';
    this.matches = [];
    this.focusScanInput();
  }

  updateQuantity(line: CartLine, quantity: number): void {
    if (quantity < 1) quantity = 1;
    if (!line.isCustom && quantity > line.availableStock) {
      this.errorMessage = `Solo hay ${line.availableStock} unidades de ${line.name} en stock.`;
      quantity = line.availableStock;
    } else {
      this.errorMessage = '';
    }
    line.quantity = quantity;
  }

  increment(line: CartLine): void {
    this.updateQuantity(line, line.quantity + 1);
  }

  decrement(line: CartLine): void {
    this.updateQuantity(line, line.quantity - 1);
  }

  removeLine(index: number): void {
    this.cart.splice(index, 1);
  }

  get total(): number {
    return this.cart.reduce((sum, l) => sum + l.unitPrice * l.quantity, 0);
  }

  // ---- Step 1 → 2: cart → payment ----
  goToPayment(): void {
    if (!this.cart.length) {
      this.errorMessage = 'Agrega al menos un producto para cobrar.';
      return;
    }
    this.errorMessage = '';
    // Default: a single cash line pre-filled with the exact total.
    this.payments = [{ method: 'Efectivo', amount: this.total }];
    this.customerService.getCustomers().subscribe(data => this.customers = data);
    this.step = 'payment';
  }

  backToCart(): void {
    this.step = 'cart';
  }

  addPaymentLine(): void {
    this.payments.push({ method: 'Efectivo', amount: 0 });
  }

  removePaymentLine(index: number): void {
    if (this.payments.length <= 1) return;
    this.payments.splice(index, 1);
  }

  // Botones rápidos de efectivo (Exacto, S/ 10, 20, 50, 100) para agilizar el mostrador/celular.
  applyQuickCash(amount: number | 'exact'): void {
    const otherPaid = this.payments
      .filter(p => p.method !== 'Efectivo')
      .reduce((sum, p) => sum + (Number(p.amount) || 0), 0);

    const targetAmount = amount === 'exact'
      ? Math.max(0, Number((this.total - otherPaid).toFixed(2)))
      : amount;

    const cashLine = this.payments.find(p => p.method === 'Efectivo');
    if (cashLine) {
      cashLine.amount = targetAmount;
    } else {
      this.payments.unshift({ method: 'Efectivo', amount: targetAmount });
    }
  }

  get totalPaid(): number {
    return this.payments.reduce((sum, p) => sum + (Number(p.amount) || 0), 0);
  }

  get cashPaid(): number {
    return this.payments
      .filter(p => p.method === 'Efectivo')
      .reduce((sum, p) => sum + (Number(p.amount) || 0), 0);
  }

  get changeDue(): number {
    return Math.max(0, this.totalPaid - this.total);
  }

  get remainingToPay(): number {
    return Math.max(0, this.total - this.totalPaid);
  }

  charge(): void {
    if (this.totalPaid < this.total) {
      this.errorMessage = `Falta cubrir S/ ${this.remainingToPay.toFixed(2)} del total.`;
      return;
    }
    if (this.changeDue > this.cashPaid) {
      this.errorMessage = 'El vuelto no puede ser mayor al efectivo recibido.';
      return;
    }
    const missingCustomer = this.payments.some(p => p.method === 'Fiado' && !p.customerId);
    if (missingCustomer) {
      this.errorMessage = 'Selecciona un cliente para el pago al fiado.';
      return;
    }

    this.charging = true;
    this.errorMessage = '';

    this.saleService.createSale({
      items: this.cart.map(l => l.isCustom
        ? { customDescription: l.name, customUnitPrice: l.unitPrice, quantity: l.quantity }
        : { productId: l.productId, quantity: l.quantity }
      ),
      payments: this.payments
    }).subscribe({
      next: (receipt) => {
        this.charging = false;
        this.lastReceipt = receipt;
        this.cart = [];
        this.step = 'receipt';
      },
      error: (err) => {
        this.charging = false;
        this.errorMessage = err?.error?.message || 'No se pudo procesar la venta.';
      }
    });
  }

  printReceipt(): void {
    window.print();
  }

  shareReceiptWhatsApp(): void {
    if (!this.lastReceipt) return;
    window.open(buildTicketWhatsappUrl(this.lastReceipt), '_blank', 'noopener');
  }

  newSale(): void {
    this.lastReceipt = null;
    this.step = 'cart';
    this.focusScanInput();
  }
}
