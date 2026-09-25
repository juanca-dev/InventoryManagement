export interface UserListItem {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
  isActive: boolean;
}

export interface UserCreate {
  email: string;
  password: string;
  fullName: string;
  role: 'Admin' | 'Operator';
}
