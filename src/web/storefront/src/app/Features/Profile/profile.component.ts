import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { UserService } from '../../Core/Services/user.service';
import { UpdateProfileRequest } from '../../Core/Models/user.models';
import { Gender } from '../../Core/Models/auth.models';
import { ProfileSidebarComponent } from '../../Shared/ProfileSidebar/profile-sidebar.component';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, ProfileSidebarComponent],
  templateUrl: './profile.component.html',
  styleUrl: './profile.component.scss'
})
export class ProfileComponent implements OnInit {
  readonly userService = inject(UserService);

  // Expose enum to template
  readonly Gender = Gender;

  // Signals from UserService (read-only view)
  readonly profile   = this.userService.profile;
  readonly isLoading = this.userService.isLoading;

  // Edit-mode state
  isEditing = signal(false);
  isSaving  = signal(false);
  saveError = signal<string | null>(null);

  // Mutable copy of the profile used while editing
  editForm: UpdateProfileRequest = {
    firstName: '',
    lastName: '',
    phone: null,
    gender: Gender.Male,
  };

  ngOnInit(): void {
    if (!this.userService.profile()) {
      this.userService.getMe().subscribe();
    }
  }

  /** Switch to edit mode and seed the form with current values */
  startEdit(): void {
    const p = this.profile();
    if (!p) return;
    this.editForm = {
      firstName: p.firstName,
      lastName:  p.lastName,
      phone:     p.phone,
      gender:    p.gender,   // already a Gender enum value
    };
    this.saveError.set(null);
    this.isEditing.set(true);
  }

  /** Discard changes and return to read mode */
  cancelEdit(): void {
    this.isEditing.set(false);
    this.saveError.set(null);
  }

  /** Submit changes via PUT /api/v1/me */
  saveEdit(): void {
    this.isSaving.set(true);
    this.saveError.set(null);

    this.userService.updateProfile(this.editForm).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.isEditing.set(false);
      },
      error: (err) => {
        console.error('Update failed', err);
        this.saveError.set('Failed to save. Please try again.');
        this.isSaving.set(false);
      }
    });
  }

}
