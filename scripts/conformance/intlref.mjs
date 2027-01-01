// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// intlref.mjs: the Intl area's reference computation, `ref:intlref@1` (corpus revision 27, milestone SJL-9.2, work
// package SJL-9.2a). It is ICU, through the reference Node.js release bundle sjl-9-001's reference.txt names: the
// newest release whose process.versions.cldr begins "48", v26.12.0 (ICU 78.3, CLDR 48.0), retrieved and checked by
// its tarball's SHA-256 (decision D17 of Broiler.VM's JSD-0082). It is neither engine's code.
// generate_intl_vectors.py writes the requests, runs this driver, and reads the answers; so, since corpus revision 33
// (milestone SJL-17.2), does generate_collation_vectors.py. They are its only callers.
//
//   <node> intlref.mjs <prelude.js> <requests.json> <answers.json>
//
// The driver refuses to run under any Node.js but the reference (process.versions' node, icu, cldr and tz). For each
// request it makes a fresh realm (vm.createContext), evaluates the corpus's prelude.js there as a global script, then
// the request's script as a separate global script, sloppy, as an engine-level runner does (SCHEMA.md section 7), and
// renders its outcome by the corpus's rendering rule:
//
//   value: <typed value>   a normal completion: a Number by its bit pattern, a String by its code units,
//                          a BigInt, a Boolean, undefined, null, `symbol` or `object`;
//   error: <Name>          a thrown object with an [[ErrorData]] slot, by its constructor's name;
//   throw: <typed value>   any other thrown value.
//
// (Until corpus revision 50 a flag, --witness, ran Node.js 22.22.0, whose formatToParts kept the U+202F of ICU's
// date-time patterns that the reference writes as U+0020. The vectors take U+0020 since, by decision D17 (b) as revised
// on 2027-01-01.)
//
// The answers file is JSON: { driver, versions, answers: [{ id, outcome }] }.

import { readFileSync, writeFileSync } from 'node:fs';
import { types } from 'node:util';
import vm from 'node:vm';

const DRIVER = 'intlref 1';
const REFERENCE = { node: '26.12.0', icu: '78.3', cldr: '48.0', tz: '2026e' };

const [preludePath, requestsPath, answersPath] = process.argv.slice(2);
if (!answersPath || process.argv.length > 5) {
  process.stderr.write('usage: intlref.mjs <prelude.js> <requests.json> <answers.json>\n');
  process.exit(2);
}
for (const [key, value] of Object.entries(REFERENCE)) {
  if (process.versions[key] !== value) {
    process.stderr.write(`intlref: process.versions.${key} is ${process.versions[key]}, not ${value}; ` +
      'this is not the reference Node.js\n');
    process.exit(3);
  }
}

function hex(n, width) {
  return n.toString(16).toUpperCase().padStart(width, '0');
}

function renderNumber(x) {
  if (Number.isNaN(x)) return 'f64:0x7FF8000000000000';
  const view = new DataView(new ArrayBuffer(8));
  view.setFloat64(0, x);
  return 'f64:0x' + hex(view.getUint32(0), 8) + hex(view.getUint32(4), 8);
}

function renderString(s) {
  let out = 'str:"';
  for (let i = 0; i < s.length; i++) {
    const c = s.charCodeAt(i);
    if (c === 0x22) out += '\\"';
    else if (c === 0x5c) out += '\\\\';
    else if (c >= 0x20 && c <= 0x7e) out += String.fromCharCode(c);
    else out += '\\u' + hex(c, 4);
  }
  return out + '"';
}

function render(v) {
  switch (typeof v) {
    case 'number': return renderNumber(v);
    case 'string': return renderString(v);
    case 'bigint': return 'bigint:' + v.toString(10);
    case 'boolean': return 'bool:' + (v ? 'true' : 'false');
    case 'undefined': return 'undefined';
    case 'symbol': return 'symbol';
    default: return v === null ? 'null' : 'object';
  }
}

const prelude = readFileSync(preludePath, 'utf8');

function outcome(script) {
  const context = vm.createContext({});
  vm.runInContext(prelude, context, { filename: 'prelude.js' });
  let value;
  try {
    value = vm.runInContext(script, context, { filename: 'vector.js', timeout: 10000 });
  } catch (e) {
    if (types.isNativeError(e)) return 'error: ' + Object.getPrototypeOf(e).constructor.name;
    return 'throw: ' + render(e);
  }
  return 'value: ' + render(value);
}

const requests = JSON.parse(readFileSync(requestsPath, 'utf8'));
const answers = requests.map(({ id, script }) => ({ id, outcome: outcome(script) }));
const versions = {};
for (const key of ['node', 'v8', 'icu', 'cldr', 'tz', 'unicode']) versions[key] = process.versions[key];
writeFileSync(answersPath, JSON.stringify({ driver: DRIVER, versions, answers }, null, 1) + '\n');
