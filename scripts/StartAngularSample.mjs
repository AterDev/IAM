import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync, rmdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

// The dev server needs a trusted HTTPS origin for Secure cookies and OIDC callbacks.
const folder = mkdtempSync(join(tmpdir(), 'iam-angular-'));
const cert = join(folder, 'localhost.pem');
const key = join(folder, 'localhost.key');
process.on('exit', () => {
  rmSync(key, { force: true });
  rmSync(cert, { force: true });
  rmdirSync(folder);
});
execFileSync('dotnet', ['dev-certs', 'https', '--export-path', cert, '--format', 'Pem', '--no-password']);
const cli = resolve('node_modules/@angular/cli/bin/ng.js');
process.argv = [process.execPath, cli];
process.argv.push('serve', '--port', '4201', '--ssl', '--ssl-cert', cert, '--ssl-key', key);
await import(pathToFileURL(cli).href);
