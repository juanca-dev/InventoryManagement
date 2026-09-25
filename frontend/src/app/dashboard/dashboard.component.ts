import { Component, OnInit, ViewChild, ElementRef, AfterViewInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Chart, registerables } from 'chart.js';
import { ProductService } from '../services/product.service';
import { MovementService } from '../services/movement.service';
import { Product } from '../models/product.model';
import { MovementSummary } from '../models/movement.model';

Chart.register(...registerables);

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.component.html'
})
export class DashboardComponent implements OnInit, AfterViewInit {
  @ViewChild('movementsChart') chartRef!: ElementRef<HTMLCanvasElement>;

  lowStockProducts: Product[] = [];
  expiringProducts: Product[] = [];
  summary: MovementSummary[] = [];
  private chart?: Chart;

  constructor(
    private productService: ProductService,
    private movementService: MovementService
  ) {}

  ngOnInit(): void {
    this.productService.getLowStock(5).subscribe(data => this.lowStockProducts = data);
    this.productService.getExpiringSoon(7).subscribe(data => this.expiringProducts = data);

    this.movementService.getSummary().subscribe(data => {
      this.summary = data;
      this.renderChart();
    });
  }

  ngAfterViewInit(): void {
    if (this.summary.length) this.renderChart();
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
            label: 'Entries',
            data: this.summary.map(s => s.entries),
            borderColor: '#0d6efd',
            backgroundColor: 'rgba(13,110,253,0.15)',
            tension: 0.3
          },
          {
            label: 'Exits',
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
