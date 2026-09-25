export type MovementType = 'Entry' | 'Exit';

export interface MovementDetailCreate {
  productId: number;
  productCode?: string;   // used client-side for the temp table
  productName?: string;   // used client-side for the temp table
  quantity: number;
}

export interface MovementCreate {
  movementType: MovementType;
  date: string;           // ISO date
  observation?: string;
  details: MovementDetailCreate[];
}

export interface MovementSummary {
  date: string;
  entries: number;
  exits: number;
}
