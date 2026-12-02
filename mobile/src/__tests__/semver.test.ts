import { describe, expect, it } from 'vitest';
import { compareSemver, isNewerVersion, parseSemver } from '../utils/semver';

describe('semver', () => {
  it('parses valid versions with or without v prefix', () => {
    expect(parseSemver('v1.0.5')).toEqual({ major: 1, minor: 0, patch: 5 });
    expect(parseSemver('2.10.0-rc1')).toEqual({ major: 2, minor: 10, patch: 0 });
    expect(parseSemver('invalid')).toBeNull();
  });

  it('compares multi-digit versions numerically rather than lexicographically', () => {
    expect(isNewerVersion('1.0.10', '1.0.9')).toBe(true);
    expect(isNewerVersion('1.1.0', '1.0.10')).toBe(true);
    expect(isNewerVersion('2.0.0', '1.9.0')).toBe(true);
    expect(isNewerVersion('1.0.5', '1.0.5')).toBe(false);
    expect(isNewerVersion('1.0.9', '1.0.10')).toBe(false);
    expect(compareSemver('1.0.10', '1.0.9')).toBe(1);
  });
});
