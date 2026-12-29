import { Subject } from './Subject';
import { SingleFlight } from './SingleFlight';

describe('Subject', () => {
  it('notifies subscribed listeners when a value is published', () => {
    // Arrange
    const sut = new Subject<number>();
    const listener = vi.fn();
    sut.subscribe(listener);

    // Act
    sut.notify(7);

    // Assert
    expect(listener).toHaveBeenCalledWith(7);
  });

  it('stops notifying a listener when it unsubscribed', () => {
    // Arrange
    const sut = new Subject<number>();
    const listener = vi.fn();
    const unsubscribe = sut.subscribe(listener);
    unsubscribe();

    // Act
    sut.notify(7);

    // Assert
    expect(listener).not.toHaveBeenCalled();
  });
});

describe('SingleFlight', () => {
  it('shares one operation when run is called concurrently', async () => {
    // Arrange
    const sut = new SingleFlight<number>();
    const operation = vi.fn().mockResolvedValue(1);

    // Act
    await Promise.all([sut.run(operation), sut.run(operation)]);

    // Assert
    expect(operation).toHaveBeenCalledTimes(1);
  });

  it('starts a new operation when the previous one has finished', async () => {
    // Arrange
    const sut = new SingleFlight<number>();
    const operation = vi.fn().mockResolvedValue(1);
    await sut.run(operation);

    // Act
    await sut.run(operation);

    // Assert
    expect(operation).toHaveBeenCalledTimes(2);
  });
});
