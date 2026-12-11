import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SaleService } from '../services/sale.service';
import { DailySummary } from '../models/sale.model';
import { todayLocal } from '../core/date.util';

@Component({
  selector: 'app-cash-closing',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './cash-closing.component.html'
})
export class CashClosingComponent implements OnInit {
  selectedDate = todayLocal();
  summary: DailySummary | null = null;
  loading = false;

  // Arqueo físico de efectivo en caja
  countedCash: number | null = null;

  constructor(private saleService: SaleService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.countedCash = null;
    this.saleService.getDailySummary(this.selectedDate).subscribe({
      next: (res) => {
        this.summary = res;
        this.loading = false;
      },
      error: () => this.loading = false
    });
  }

  isToday(): boolean {
    return this.selectedDate === todayLocal();
  }

  get cashDifference(): number | null {
    if (this.countedCash === null || this.countedCash === undefined || !this.summary) return null;
    return Number((this.countedCash - this.summary.expectedCash).toFixed(2));
  }
}
