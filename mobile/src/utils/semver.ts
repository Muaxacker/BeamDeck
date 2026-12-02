export interface SemVer {
  major: number;
  minor: number;
  patch: number;
}

export function parseSemver(raw: string | null | undefined): SemVer | null {
  if (!raw) return null;
  const clean = raw.trim().replace(/^[vV]/, '').split('-')[0];
  const parts = clean.split('.');
  if (parts.length < 2 || parts.length > 4) return null;

  const major = Number(parts[0]);
  const minor = Number(parts[1]);
  const patch = parts.length >= 3 ? Number(parts[2]) : 0;

  if (!Number.isInteger(major) || major < 0) return null;
  if (!Number.isInteger(minor) || minor < 0) return null;
  if (!Number.isInteger(patch) || patch < 0) return null;

  return { major, minor, patch };
}

export function compareSemver(a: string, b: string): number {
  const va = parseSemver(a);
  const vb = parseSemver(b);
  if (!va || !vb) return 0;

  if (va.major !== vb.major) return va.major > vb.major ? 1 : -1;
  if (va.minor !== vb.minor) return va.minor > vb.minor ? 1 : -1;
  if (va.patch !== vb.patch) return va.patch > vb.patch ? 1 : -1;
  return 0;
}

export function isNewerVersion(candidate: string, current: string): boolean {
  return compareSemver(candidate, current) > 0;
}
