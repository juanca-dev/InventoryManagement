export interface Customer {
  id: number;
  fullName: string;
  phone: string | null;
  balance: number;
  isActive: boolean;
}

export interface CustomerCreate {
  fullName: string;
  phone?: string;
}

export interface CustomerPaymentCreate {
  amount: number;
  note?: string;
}

export interface CustomerTransaction {
  id: number;
  type: 'Charge' | 'Payment';
  amount: number;
  date: string;
  movementId: number | null;
  note: string | null;
}
