const { spawn } = require('node:child_process');

const ng = require.resolve('@angular/cli/bin/ng.js');
const args = ['serve'];

if (process.env.PORT) {
  args.push('--port', process.env.PORT);
}

const child = spawn(process.execPath, [ng, ...args], { stdio: 'inherit' });
child.on('exit', (code, signal) => {
  if (signal) {
    process.kill(process.pid, signal);
  }
  process.exit(code ?? 1);
});
