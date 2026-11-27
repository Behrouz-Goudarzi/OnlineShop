export interface ProductCommentItem {
  id: string;
  productId: string;
  displayName: string;
  text: string;
  createdAt: string;
  isApproved: boolean;
}

export interface ContactMessageItem {
  id: string;
  name: string;
  phone?: string | null;
  email?: string | null;
  subject?: string | null;
  text: string;
  isHandled: boolean;
  createdAt: string;
}
