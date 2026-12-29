import { render, screen } from '@testing-library/react';
import { App } from './App';

describe('App', () => {
  it('shows the product name when rendered', () => {
    // Arrange

    // Act
    render(<App />);

    // Assert
    expect(screen.getByRole('heading', { name: 'EpicCloud' })).toBeInTheDocument();
  });
});
