import { describe, expect, it } from 'vitest';
import { buildWsUrl, parsePairingUrl } from '../utils/pairing';

describe('pairing utilities', () => {
  it('parses valid BeamDeck QR pairing URLs', () => {
    expect(parsePairingUrl('http://192.168.1.25:5178/?token=abcd1234efgh5678')).toEqual({
      host: '192.168.1.25:5178',
      token: 'abcd1234efgh5678'
    });
  });

  it('rejects invalid or missing tokens and non-http protocols', () => {
    expect(parsePairingUrl('not-a-url')).toBeNull();
    expect(parsePairingUrl('javascript:alert(1)')).toBeNull();
    expect(parsePairingUrl('http://192.168.1.25:5178/?token=short')).toBeNull();
    expect(parsePairingUrl('http://192.168.1.25:5178/')).toBeNull();
  });

  it('uses ws:// inside Capacitor localhost even if protocol is https', () => {
    expect(buildWsUrl('192.168.1.25:5178', 'tok123456', 'https:', 'localhost')).toBe(
      'ws://192.168.1.25:5178/ws?token=tok123456'
    );
    expect(buildWsUrl('192.168.1.25:5177', 'tok123456', 'https:', '192.168.1.25')).toBe(
      'wss://192.168.1.25:5177/ws?token=tok123456'
    );
  });
});
