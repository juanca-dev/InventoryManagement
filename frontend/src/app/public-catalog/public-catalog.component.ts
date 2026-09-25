import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CatalogService } from '../services/catalog.service';
import { GalleryItem } from '../models/catalog.model';
import { environment } from '../../environments/environment';
import { STORE_INFO } from '../core/store-info';

@Component({
  selector: 'app-public-catalog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './public-catalog.component.html'
})
export class PublicCatalogComponent implements OnInit {
  // Image URLs from the API are relative ("/uploads/gallery/x.jpg") so they work
  // whether the frontend is same-origin (production) or on :4200 (local dev).
  readonly apiOrigin = environment.apiUrl.replace(/\/api$/, '');

  readonly occasions = ['Cumpleaños', 'Aniversario', 'Día del Niño', 'Baby Shower', 'Otro'];

  gallery: GalleryItem[] = [];
  loadingGallery = true;

  selectedPhoto: File | null = null;
  photoPreviewUrl: string | null = null;

  submitting = false;
  submitError = '';
  submitSuccess = false;

  orderForm: FormGroup = this.fb.group({
    customerName: ['', Validators.required],
    customerPhone: ['', Validators.required],
    occasion: ['', Validators.required],
    message: ['']
  });

  constructor(private fb: FormBuilder, private catalogService: CatalogService) {}

  ngOnInit(): void {
    this.catalogService.getGallery().subscribe({
      next: (items) => { this.gallery = items; this.loadingGallery = false; },
      error: () => this.loadingGallery = false
    });
  }

  onPhotoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.selectedPhoto = file;
    this.photoPreviewUrl = file ? URL.createObjectURL(file) : null;
  }

  submit(): void {
    if (this.orderForm.invalid) {
      this.orderForm.markAllAsTouched();
      return;
    }

    this.submitting = true;
    this.submitError = '';

    const { customerName, customerPhone, occasion, message } = this.orderForm.value;

    const formData = new FormData();
    formData.append('CustomerName', customerName);
    formData.append('CustomerPhone', customerPhone);
    formData.append('Occasion', occasion);
    if (message) formData.append('Message', message);
    if (this.selectedPhoto) formData.append('photo', this.selectedPhoto);

    this.catalogService.submitOrder(formData).subscribe({
      next: () => {
        this.submitting = false;
        this.submitSuccess = true;

        // Hand off to WhatsApp with the request pre-filled, so the client can
        // confirm it directly with the store instead of just waiting silently.
        const text = encodeURIComponent(
          `¡Hola! Acabo de pedir un detalle personalizado 🎁\n` +
          `Nombre: ${customerName}\n` +
          `Ocasión: ${occasion}` +
          (message ? `\nMensaje: ${message}` : '')
        );
        window.open(`https://wa.me/${STORE_INFO.whatsappNumber}?text=${text}`, '_blank');

        this.orderForm.reset();
        this.selectedPhoto = null;
        this.photoPreviewUrl = null;
      },
      error: (err) => {
        this.submitting = false;
        this.submitError = err?.error?.message || 'No se pudo enviar tu pedido. Intenta de nuevo.';
      }
    });
  }
}
