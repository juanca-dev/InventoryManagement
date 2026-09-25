export interface GalleryItem {
  id: number;
  title: string;
  description?: string;
  occasion?: string;
  startingPrice?: number;
  imageUrl: string;
}

export type CustomOrderStatus = 'Pending' | 'InProgress' | 'Ready' | 'Delivered' | 'Cancelled';

export interface CustomOrder {
  id: number;
  customerName: string;
  customerPhone: string;
  occasion: string;
  message?: string;
  photoUrl?: string;
  status: CustomOrderStatus;
  price?: number;
  dueDate?: string;
  staffNotes?: string;
  createdAt: string;
}

export interface CustomOrderUpdate {
  status: string;
  price?: number;
  dueDate?: string;
  staffNotes?: string;
}
