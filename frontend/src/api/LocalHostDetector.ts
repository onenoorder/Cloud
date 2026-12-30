const LOCAL_HOSTNAMES: readonly string[] = ['localhost', '127.0.0.1', '[::1]', '::1'];

export class LocalHostDetector {
  isLocal(hostname: string): boolean {
    return LOCAL_HOSTNAMES.includes(hostname.toLowerCase());
  }
}
