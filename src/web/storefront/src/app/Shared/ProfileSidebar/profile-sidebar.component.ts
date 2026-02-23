import { Component, inject, ViewEncapsulation } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { UserService } from '../../Core/Services/user.service';
import { AuthService } from '../../Core/Services/auth.service';

@Component({
  selector: 'app-profile-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './profile-sidebar.component.html',
  styleUrl: './profile-sidebar.component.scss',
  encapsulation: ViewEncapsulation.None,
})
export class ProfileSidebarComponent {
  private readonly userService  = inject(UserService);
  private readonly authService  = inject(AuthService);

  /** Full name — prefers profile data, falls back to auth token claim */
  get displayName(): string {
    const p = this.userService.profile();
    if (p) return `${p.firstName} ${p.lastName}`.trim();
    return this.authService.currentUser()?.name ?? '';
  }
}
