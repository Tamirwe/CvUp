import type { PdfJs } from "@react-pdf-viewer/core";

// pdfjs-dist up to 4.1.392 can run JavaScript hidden in a malicious PDF
// (GHSA-wgrm-67xf-hhpq). CVs come from unknown senders, so every Viewer must
// pass this as transformGetDocumentParams.
export const safePdfParams = (options: PdfJs.GetDocumentParams): PdfJs.GetDocumentParams =>
  Object.assign({}, options, { isEvalSupported: false });
