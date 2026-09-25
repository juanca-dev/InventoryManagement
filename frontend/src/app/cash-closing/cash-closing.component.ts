import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SaleService } from '../services/sale.service';
import { DailySummary } from '../models/sale.model';

@Component({
  selector: 'app-cash-closing',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './cash-closing.component.html'
})
export class CashClosingComponent implements OnInit {
  selectedDate = new Date().toISOString().substring(0, 10);
  summary: DailySummary | null = null;
  loading = false;

  constructor(private saleService: SaleService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.saleService.getDailySummary(this.selectedDate).subscribe({
      next: (res) => {
        this.summary = res;
        this.loading = false;
      },
      error: () => this.loading = false
    });
  }

  isToday(): boolean {
    return this.selectedDate === new Date().toISOString().substring(0, 10);
  }
}
