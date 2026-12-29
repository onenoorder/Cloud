import { ConnectErrorTranslator } from '../errors/ConnectErrorTranslator';

export class ApiCallGuard {
  constructor(private readonly translator: ConnectErrorTranslator) {}

  async run<T>(call: () => Promise<T>): Promise<T> {
    let result: T;
    try {
      result = await call();
    } catch (error) {
      throw this.translator.translate(error);
    }
    return result;
  }
}
