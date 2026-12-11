import { Component, OnInit, ViewChild, ElementRef, AfterViewInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Chart, registerables } from 'chart.js';
import { ProductService } from '../services/product.service';
import { MovementService } from '../services/movement.service';
import { CatalogService } from '../services/catalog.service';
import { Product } from '../models/product.model';
import { MovementSummary } from '../models/movement.model';
import { CustomOrder } from '../models/catalog.model';

Chart.register(...registerables);

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.component.html'
})
export class DashboardComponent implements OnInit, AfterViewInit {
  @ViewChild('movementsChart') chartRef!: ElementRef<HTMLCanvasElement>;

  lowStockProducts: Product[] = [];
  expiringProducts: Product[] = [];
  upcomingOrders: CustomOrder[] = [];
  summary: MovementSummary[] = [];
  private chart?: Chart;

  constructor(
    private productService: ProductService,
    private movementService: MovementService,
    private catalogService: CatalogService
  ) {}

  ngOnInit(): void {
    this.productService.getLowStock(5).subscribe(data => this.lowStockProducts = data);
    this.productService.getExpiringSoon(7).subscribe(data => this.expiringProducts = data);
    this.catalogService.getUpcomingOrders(2).subscribe({
      next: data => this.upcomingOrders = data,
      error: () => this.upcomingOrders = []
    });

    this.movementService.getSummary().subscribe(data => {
      this.summary = data;
      this.renderChart();
    });
  }

  ngAfterViewInit(): void {
    if (this.summary.length) this.renderChart();
  }

  isOverdue(dueDate?: string): boolean {
    if (!dueDate) return false;
    return new Date(dueDate).getTime() < Date.now();
  }

  private renderChart(): void {
    if (!this.chartRef) return;
    this.chart?.destroy();

    this.chart = new Chart(this.chartRef.nativeElement, {
      type: 'line',
      data: {
        labels: this.summary.map(s => s.date),
        datasets: [
          {
            label: 'Entradas',
            data: this.summary.map(s => s.entries),
            borderColor: '#0d6efd',
            backgroundColor: 'rgba(13,110,253,0.15)',
            tension: 0.3
          },
          {
            label: 'Salidas',
            data: this.summary.map(s => s.exits),
            borderColor: '#198754',
            backgroundColor: 'rgba(25,135,84,0.15)',
            tension: 0.3
          }
        ]
      },
      options: {
        responsive: true,
        plugins: { legend: { position: 'top' } }
      }
    });
  }
}
