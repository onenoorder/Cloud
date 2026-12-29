import { createGrpcWebTransport } from '@connectrpc/connect-web';
import type { Interceptor, Transport } from '@connectrpc/connect';

export class TransportFactory {
  constructor(private readonly baseUrl: string) {}

  createPublic(): Transport {
    return createGrpcWebTransport({ baseUrl: this.baseUrl });
  }

  createSecured(interceptor: Interceptor): Transport {
    return createGrpcWebTransport({ baseUrl: this.baseUrl, interceptors: [interceptor] });
  }
}
