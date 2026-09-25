import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SaleService } from '../services/sale.service';
import { ProductSalesReport } from '../models/sale.model';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './reports.component.html'
})
export class ReportsComponent implements OnInit {
  startDate = '';
  endDate = '';

  topProducts: ProductSalesReport[] = [];
  leastProducts: ProductSalesReport[] = [];

  constructor(private saleService: SaleService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    const start = this.startDate || undefined;
    const end = this.endDate || undefined;

    this.saleService.getTopProducts(start, end, 10, 'desc').subscribe(data => this.topProducts = data);
    this.saleService.getTopProducts(start, end, 10, 'asc').subscribe(data => this.leastProducts = data);
  }

  onDateChange(): void {
    this.load();
  }

  clearDates(): void {
    this.startDate = '';
    this.endDate = '';
    this.load();
  }
}
