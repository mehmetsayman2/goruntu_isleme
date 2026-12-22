interface ChromeWebView {
  postMessage: (message: unknown) => void;
  addEventListener: (type: 'message', listener: (event: { data: unknown }) => void) => void;
  removeEventListener: (type: 'message', listener: (event: { data: unknown }) => void) => void;
}

declare global {
  interface Window {
    chrome?: { webview?: ChromeWebView };
  }
}

export function isWebView2Host(): boolean {
  return Boolean(window.chrome?.webview?.postMessage);
}

export function postToHost(type: string, payload: object): void {
  window.chrome?.webview?.postMessage({ type, payload });
}

export function subscribeHost(
  onMessage: (type: string, payload: unknown) => void
): () => void {
  const webview = window.chrome?.webview;
  if (!webview) return () => {};
  const handler = (event: { data: unknown }) => {
    const msg = event.data as { type?: string; payload?: unknown } | null;
    if (msg && typeof msg.type === 'string') onMessage(msg.type, msg.payload);
  };
  webview.addEventListener('message', handler);
  return () => webview.removeEventListener('message', handler);
}
