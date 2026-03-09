export interface BinCollection {
  binType: string;
  colour: string;
  nextCollectionDate: string;
  icon: string | null;
}

export interface BinCollectionResult {
  success: boolean;
  error: string | null;
  collections: BinCollection[] | null;
}
