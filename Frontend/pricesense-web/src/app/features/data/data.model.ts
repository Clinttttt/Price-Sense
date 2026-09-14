export interface PaginatedList<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
  readonly totalPages: number;
  readonly hasPreviousPage: boolean;
  readonly hasNextPage: boolean;
}

export interface DatasetImport {
  readonly id: string;
  readonly fileName: string;
  readonly sourceProvider: string;
  readonly datasetVersion: string;
  readonly mode: string;
  readonly status: string;
  readonly coverageStart: string | null;
  readonly coverageEnd: string | null;
  readonly totalRows: number;
  readonly acceptedRows: number;
  readonly revisedRows: number;
  readonly duplicateRows: number;
  readonly rejectedRows: number;
  readonly checksumSha256: string;
  readonly importedBy: string;
  readonly importedAt: string;
  readonly failureReason: string | null;
}

export interface RowError {
  readonly rowNumber: number;
  readonly column: string;
  readonly rawValue: string;
  readonly message: string;
}

/** One stored price observation, as returned by the observation search. */
export interface Observation {
  readonly id: number;
  readonly commodityId: number;
  readonly commodityName: string;
  readonly municipalityId: number;
  readonly municipalityName: string;
  readonly period: string;
  readonly price: number;
  readonly unit: string;
  readonly datasetImportId: string | null;
  readonly sourceProvider: string | null;
}

export interface DatasetImportDetail extends DatasetImport {
  readonly observationsFromThisImport: number;
  readonly errors: readonly RowError[];
}

export interface ImportResult {
  readonly importId: string;
  readonly status: string;
  readonly totalRows: number;
  readonly acceptedRows: number;
  readonly revisedRows: number;
  readonly duplicateRows: number;
  readonly rejectedRows: number;
  readonly coverageStart: string | null;
  readonly coverageEnd: string | null;
  readonly checksumSha256: string;
  readonly errors: readonly RowError[];
}

export interface SeriesOutcome {
  readonly commodityCode: string;
  readonly commodityName: string;
  readonly psaLabel: string;
  readonly added: number;
  readonly revised: number;
  readonly unchanged: number;
  readonly problem: string | null;
}

export interface PsaSyncResult {
  readonly importId: string;
  readonly provider: string;
  readonly geography: string;
  readonly seriesRequested: number;
  readonly seriesWithData: number;
  readonly seriesUnavailable: number;
  readonly added: number;
  readonly revised: number;
  readonly coverageStart: string | null;
  readonly coverageEnd: string | null;
  readonly outcomes: readonly SeriesOutcome[];
}
