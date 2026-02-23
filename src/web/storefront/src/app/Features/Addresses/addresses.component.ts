import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AddressService } from '../../Core/Services/address.service';
import { AddressForm, AddressLabel, UpdateAddressRequest } from '../../Core/Models/address.models';
import { ProfileSidebarComponent } from '../../Shared/ProfileSidebar/profile-sidebar.component';

@Component({
  selector: 'app-addresses',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, ProfileSidebarComponent],
  templateUrl: './addresses.component.html',
  styleUrl: './addresses.component.scss'
})
export class AddressesComponent implements OnInit {
  readonly addressService = inject(AddressService);

  // Expose enum to template
  readonly AddressLabel = AddressLabel;

  // ── Read-only views into service state ──
  readonly addresses = this.addressService.addresses;
  readonly isLoading = this.addressService.isLoading;
  readonly error     = this.addressService.error;

  // ── Local UI-only state ──────────────────
  showForm     = signal(false);
  isSaving     = signal(false);
  saveError    = signal<string | null>(null);
  activeMenuId = signal<string | null>(null);
  deleteError  = signal<string | null>(null);

  /** When non-null we are in EDIT mode; holds the id being edited */
  editingId    = signal<string | null>(null);

  form: AddressForm = this.emptyForm();

  readonly states = [
    'Andhra Pradesh', 'Arunachal Pradesh', 'Assam', 'Bihar', 'Chhattisgarh',
    'Goa', 'Gujarat', 'Haryana', 'Himachal Pradesh', 'Jharkhand', 'Karnataka',
    'Kerala', 'Madhya Pradesh', 'Maharashtra', 'Manipur', 'Meghalaya', 'Mizoram',
    'Nagaland', 'Odisha', 'Punjab', 'Rajasthan', 'Sikkim', 'Tamil Nadu',
    'Telangana', 'Tripura', 'Uttar Pradesh', 'Uttarakhand', 'West Bengal',
    'Andaman and Nicobar Islands', 'Chandigarh', 'Dadra and Nagar Haveli and Daman and Diu',
    'Delhi', 'Jammu and Kashmir', 'Ladakh', 'Lakshadweep', 'Puducherry'
  ];

  ngOnInit(): void {
    this.addressService.loadAddresses().subscribe();
  }

  // ── Add form ─────────────────────────────
  openForm(): void {
    this.editingId.set(null);
    this.form = this.emptyForm();
    this.saveError.set(null);
    this.showForm.set(true);
  }

  cancelForm(): void {
    this.showForm.set(false);
    this.editingId.set(null);
    this.saveError.set(null);
  }

  saveAddress(): void {
    if (this.editingId()) {
      this.saveEdit();
    } else {
      this.saveNew();
    }
  }

  // ── Edit helpers ─────────────────────────
  startEdit(id: string): void {
    const addr = this.addresses().find(a => a.id === id);
    if (!addr) return;

    this.editingId.set(id);
    this.form = {
      label:        addr.label,
      addressLine1: addr.addressLine1,
      addressLine2: addr.addressLine2 ?? null,
      city:         addr.city,
      state:        addr.state,
      postalCode:   addr.postalCode,
      country:      addr.country,
      isDefault:    addr.isDefault,
    };
    this.saveError.set(null);
    this.showForm.set(true);
    this.closeMenu();
  }

  private saveNew(): void {
    this.isSaving.set(true);
    this.saveError.set(null);

    this.addressService.addAddress(this.form).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.showForm.set(false);
      },
      error: () => {
        this.saveError.set('Could not save address. Please try again.');
        this.isSaving.set(false);
      }
    });
  }

  private saveEdit(): void {
    const id = this.editingId()!;
    this.isSaving.set(true);
    this.saveError.set(null);

    const payload: UpdateAddressRequest = { id, ...this.form };

    this.addressService.updateAddress(payload).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.showForm.set(false);
        this.editingId.set(null);
      },
      error: () => {
        this.saveError.set('Could not update address. Please try again.');
        this.isSaving.set(false);
      }
    });
  }

  // ── Three-dot menu ──────────────────────
  toggleMenu(id: string, event: Event): void {
    event.stopPropagation();
    this.activeMenuId.update(cur => cur === id ? null : id);
  }

  closeMenu(): void {
    this.activeMenuId.set(null);
  }

  deleteAddress(id: string): void {
    this.deleteError.set(null);
    this.closeMenu();
    this.addressService.deleteAddress(id).subscribe({
      error: () => {
        this.deleteError.set('Could not delete address. Please try again.');
      }
    });
  }

  // ── Display helpers ─────────────────────
  labelName(label: AddressLabel): string {
    return this.addressService.labelName(label);
  }

  private emptyForm(): AddressForm {
    return {
      label:        AddressLabel.Home,
      addressLine1: '',
      addressLine2: null,
      city:         '',
      state:        '',
      postalCode:   '',
      country:      'India',
      isDefault:    false,
    };
  }
}
