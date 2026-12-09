export function renderVersionedServiceWorker(source: string, revision: string): string;
export function getIndexBuildAssets(indexHtml: string): string[];
export function renderBuildServiceWorker(source: string, indexHtml: string, distDirectory: string): Promise<string>;
export function createBuildRevision(distDirectory: string, serviceWorkerSource?: string | Uint8Array): Promise<string>;
