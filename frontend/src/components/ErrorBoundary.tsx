import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import { Component } from 'react';
import type { ReactNode } from 'react';
import { errorMessageOf } from '../errors/ErrorMessageResolver';

interface ErrorBoundaryProps {
  readonly children: ReactNode;
}

interface ErrorBoundaryState {
  readonly failure: { readonly error: unknown } | null;
}

export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { failure: null };

  static getDerivedStateFromError(error: unknown): ErrorBoundaryState {
    return { failure: { error } };
  }

  private readonly reset = (): void => this.setState({ failure: null });

  render(): ReactNode {
    const { failure } = this.state;
    return failure === null ? this.props.children : this.renderFallback(failure.error);
  }

  private renderFallback(error: unknown): ReactNode {
    return (
      <Alert severity="error" action={<Button onClick={this.reset}>Try again</Button>}>
        {errorMessageOf(error)}
      </Alert>
    );
  }
}
