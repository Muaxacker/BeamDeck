export interface PairingPayload {
  host: string;
  token: string;
}

export function parsePairingUrl(raw: string): PairingPayload | null {
  if (!raw || typeof raw !== 'string') return null;
  try {
    const url = new URL(raw.trim());
    if (url.protocol !== 'http:' && url.protocol !== 'https:') return null;
    const token = url.searchParams.get('token')?.trim();
    if (!token || token.length < 8 || token.length > 128) return null;
    if (!url.host) return null;
    return { host: url.host, token };
  } catch {
    return null;
  }
}

export function buildWsUrl(host: string, token: string, protocol: string, hostname: string): string {
  const isRemoteHttps =
    protocol === 'https:' && hostname !== 'localhost' && hostname !== '127.0.0.1';
  const wsProto = isRemoteHttps ? 'wss:' : 'ws:';
  return `${wsProto}//${host}/ws?token=${encodeURIComponent(token)}`;
}
