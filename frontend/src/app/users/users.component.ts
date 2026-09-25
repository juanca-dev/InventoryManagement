import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { UserService } from '../services/user.service';
import { UserListItem } from '../models/user.model';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './users.component.html'
})
export class UsersComponent implements OnInit {
  users: UserListItem[] = [];
  errorMessage = '';
  successMessage = '';

  // New employee modal
  showNewModal = false;
  savingNew = false;
  newForm: FormGroup = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
    fullName: ['', Validators.required],
    role: ['Operator', Validators.required]
  });

  // Reset password modal
  resettingUser: UserListItem | null = null;
  savingReset = false;
  resetForm: FormGroup = this.fb.group({
    newPassword: ['', [Validators.required, Validators.minLength(6)]]
  });

  constructor(private fb: FormBuilder, private userService: UserService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.userService.getUsers().subscribe(users => this.users = users);
  }

  openNewModal(): void {
    this.newForm.reset({ email: '', password: '', fullName: '', role: 'Operator' });
    this.errorMessage = '';
    this.showNewModal = true;
  }

  closeNewModal(): void {
    this.showNewModal = false;
  }

  createUser(): void {
    if (this.newForm.invalid) {
      this.newForm.markAllAsTouched();
      return;
    }
    this.savingNew = true;
    this.errorMessage = '';

    this.userService.createUser(this.newForm.value).subscribe({
      next: () => {
        this.savingNew = false;
        this.showNewModal = false;
        this.successMessage = 'Empleado creado correctamente.';
        this.load();
      },
      error: (err) => {
        this.savingNew = false;
        this.errorMessage = err?.error?.message || 'No se pudo crear el usuario.';
      }
    });
  }

  openResetModal(user: UserListItem): void {
    this.resettingUser = user;
    this.resetForm.reset({ newPassword: '' });
    this.errorMessage = '';
    this.showNewModal = false;
  }

  closeResetModal(): void {
    this.resettingUser = null;
  }

  submitReset(): void {
    if (!this.resettingUser || this.resetForm.invalid) {
      this.resetForm.markAllAsTouched();
      return;
    }
    this.savingReset = true;
    this.errorMessage = '';

    this.userService.resetPassword(this.resettingUser.id, this.resetForm.value.newPassword).subscribe({
      next: () => {
        this.savingReset = false;
        this.successMessage = `Contraseña actualizada para ${this.resettingUser?.fullName}.`;
        this.resettingUser = null;
      },
      error: (err) => {
        this.savingReset = false;
        this.errorMessage = err?.error?.message || 'No se pudo actualizar la contraseña.';
      }
    });
  }

  toggleActive(user: UserListItem): void {
    const action = user.isActive ? this.userService.deactivate(user.id) : this.userService.reactivate(user.id);
    action.subscribe(() => this.load());
  }
}
