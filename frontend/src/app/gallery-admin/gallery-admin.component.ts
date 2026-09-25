import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CatalogService } from '../services/catalog.service';
import { GalleryItem } from '../models/catalog.model';
import { environment } from '../../environments/environment';

@Component({
  selector: 'app-gallery-admin',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './gallery-admin.component.html'
})
export class GalleryAdminComponent implements OnInit {
  readonly apiOrigin = environment.apiUrl.replace(/\/api$/, '');
  readonly occasions = ['Cumpleaños', 'Aniversario', 'Día del Niño', 'Baby Shower', 'Otro'];

  items: GalleryItem[] = [];
  loading = true;

  selectedPhoto: File | null = null;
  photoPreviewUrl: string | null = null;

  saving = false;
  errorMessage = '';
  successMessage = '';

  form: FormGroup = this.fb.group({
    title: ['', Validators.required],
    occasion: [''],
    startingPrice: [null],
    description: ['']
  });

  constructor(private fb: FormBuilder, private catalogService: CatalogService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.catalogService.getGallery().subscribe({
      next: (items) => { this.items = items; this.loading = false; },
      error: () => this.loading = false
    });
  }

  onPhotoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.selectedPhoto = file;
    this.photoPreviewUrl = file ? URL.createObjectURL(file) : null;
  }

  submit(): void {
    if (this.form.invalid || !this.selectedPhoto) {
      this.form.markAllAsTouched();
      if (!this.selectedPhoto) this.errorMessage = 'Selecciona una foto para el ejemplo.';
      return;
    }

    this.saving = true;
    this.errorMessage = '';
    this.successMessage = '';

    const formData = new FormData();
    formData.append('title', this.form.value.title);
    if (this.form.value.occasion) formData.append('occasion', this.form.value.occasion);
    if (this.form.value.startingPrice) formData.append('startingPrice', this.form.value.startingPrice);
    if (this.form.value.description) formData.append('description', this.form.value.description);
    formData.append('photo', this.selectedPhoto);

    this.catalogService.addGalleryItem(formData).subscribe({
      next: () => {
        this.saving = false;
        this.successMessage = 'Ejemplo agregado al catálogo público.';
        this.form.reset();
        this.selectedPhoto = null;
        this.photoPreviewUrl = null;
        this.load();
      },
      error: (err) => {
        this.saving = false;
        this.errorMessage = err?.error?.message || 'No se pudo subir el ejemplo.';
      }
    });
  }

  remove(item: GalleryItem): void {
    if (!confirm(`¿Quitar "${item.title}" del catálogo público?`)) return;
    this.catalogService.deactivateGalleryItem(item.id).subscribe(() => this.load());
  }
}
