import { Component, type ErrorInfo, type ReactNode } from 'react';

interface Props { children: ReactNode }
interface State { error: Error | null }

export class ErrorBoundary extends Component<Props, State> {
  state: State = { error: null };

  static getDerivedStateFromError(error: Error): State {
    return { error };
  }

  componentDidCatch(error: Error, info: ErrorInfo): void {
    // Keep the diagnostic local; never log tokens or request headers.
    console.error('BackOffice render error', error.name, info.componentStack);
  }

  render() {
    if (!this.state.error) return this.props.children;
    return (
      <main className="app-centered">
        <section className="panel" role="alert">
          <h1>صفحه بارگذاری نشد</h1>
          <p>یک خطای غیرمنتظره رخ داد. صفحه را دوباره باز کنید.</p>
          <button type="button" className="button" onClick={() => window.location.reload()}>بارگذاری دوباره</button>
        </section>
      </main>
    );
  }
}
