import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CartService } from '../../Core/Services/cart.service';

@Component({
    selector: 'app-checkout',
    imports: [CommonModule, ReactiveFormsModule, RouterLink],
    templateUrl: './checkout.component.html',
    styleUrl: './checkout.component.scss'
})
export class CheckoutComponent {
  cartService = inject(CartService);
  fb = inject(FormBuilder);
  
  checkoutForm: FormGroup;
  isSubmitting = false;

  constructor() {
    this.checkoutForm = this.fb.group({
      firstName: ['', Validators.required],
      lastName: ['', Validators.required],
      email: ['', [Validators.required, Validators.email]],
      phone: ['', Validators.required],
      address: ['', Validators.required],
      city: ['', Validators.required],
      country: ['US', Validators.required],
      zipCode: ['', Validators.required],
      createAccount: [false],
      paymentMethod: ['cod', Validators.required]
    });
  }

  placeOrder() {
    if (this.checkoutForm.invalid) {
      this.checkoutForm.markAllAsTouched();
      return;
    }

    this.isSubmitting = true;
    
    const orderData = {
      billingDetails: this.checkoutForm.value,
      items: this.cartService.items(),
      total: this.cartService.cartTotal()
    };

    console.log('Order Placed:', orderData);
    alert('Order placed successfully! Check console for details.');
    
    // Simulate API call
    setTimeout(() => {
      this.cartService.clearCart();
      this.isSubmitting = false;
      this.checkoutForm.reset();
    }, 1000);
  }
}
