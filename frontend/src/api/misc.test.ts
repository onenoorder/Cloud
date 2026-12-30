import { ApiServicesFactory } from './ApiServicesFactory';
import { BrowserFileSaver } from './BrowserFileSaver';
import { FolderPathResolver } from './FolderPathResolver';
import { MIN_PASSWORD_LENGTH, PasswordPolicy } from './PasswordPolicy';
import { InMemoryRefreshTokenStore } from './TokenStore';
import { TransportFactory } from './TransportFactory';
import { aFolder, aRootFolder } from '../test-utils/fakes';

describe('FolderPathResolver', () => {
  it('returns the chain from the root to the folder when resolving', async () => {
    // Arrange
    const folders = { root: aRootFolder(), a: aFolder({ id: 'a', parentId: 'root' }), b: aFolder({ id: 'b', parentId: 'a' }) };
    const sut = new FolderPathResolver(async (id) => folders[id as keyof typeof folders]);

    // Act
    const chain = await sut.resolve('b');

    // Assert
    expect(chain.map((f) => f.id)).toEqual(['root', 'a', 'b']);
  });
});

describe('PasswordPolicy', () => {
  it.each([
    ['x'.repeat(MIN_PASSWORD_LENGTH), true],
    ['x'.repeat(MIN_PASSWORD_LENGTH - 1), false],
  ])('judges %j acceptable=%s when checking the minimum length', (password, expected) => {
    // Arrange
    const sut = new PasswordPolicy();

    // Act
    const acceptable = sut.isAcceptable(password);

    // Assert
    expect(acceptable).toBe(expected);
  });
});

describe('BrowserFileSaver', () => {
  it('clicks a download anchor and revokes the object url when saving', () => {
    // Arrange
    const urls = { createObjectURL: vi.fn(() => 'blob:x'), revokeObjectURL: vi.fn() };
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
    const sut = new BrowserFileSaver(document, urls);

    // Act
    sut.save(new Blob(['x']), 'a.txt');

    // Assert
    expect([click.mock.calls.length, urls.revokeObjectURL.mock.calls[0]?.[0]]).toEqual([1, 'blob:x']);
    click.mockRestore();
  });
});

describe('TransportFactory', () => {
  it('creates public and secured transports when asked', () => {
    // Arrange
    const sut = new TransportFactory('/grpc');

    // Act
    const transports = [sut.createPublic(), sut.createSecured((next) => next)];

    // Assert
    expect(transports.map((t) => typeof t.unary)).toEqual(['function', 'function']);
  });
});

describe('ApiServicesFactory', () => {
  it('assembles all services when created', () => {
    // Arrange
    const sut = new ApiServicesFactory({ baseUrl: '/grpc', refreshStore: new InMemoryRefreshTokenStore(), document, createId: () => 'id' });

    // Act
    const services = sut.create();

    // Assert
    expect(Object.keys(services).sort()).toEqual(['admin', 'files', 'folderUploads', 'folders', 'saver', 'session', 'uploads']);
  });
});
