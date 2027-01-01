// Writes the texts WebDateTests reads, each with V8's answer: the reference of DateParseDialect.Web.
//
//     TZ=Etc/GMT-5 node scripts/conformance/web_date_texts.js 2400 > Broiler.ECMAScript/Broiler.ECMAScript.Algorithms.Tests/Time/web-date-texts.txt
//
// The texts have the shapes dates have on the web - slash dates, month names, the format and what is nearly it, clocks
// with AM or PM, zones, engines' own renderings - and half of them are damaged by a character or two, which is where
// readings part. Each line is a JSON array: the text, and V8's time value, or null for an invalid date. Local time is
// five hours ahead of UTC all year, so a text read as local time where it names a zone, or the reverse, shows.
//
// A text the dialect reads otherwise than V8 on purpose is left out (`onPurpose`); WebDateTests holds those one by one.
// The third argument is another seed: a longer run of another seed is how the dialect was first compared (3,600,000 texts).
'use strict';

if (new Date(0).getTimezoneOffset() !== -300 || new Date(1e13).getTimezoneOffset() !== -300)
  throw new Error('run this under TZ=Etc/GMT-5');

const count = Number(process.argv[2] || 2400);
let state = BigInt(process.argv[3] || 20270101);
function below(n) {
  state = (state * 6364136223846793005n + 1442695040888963407n) & ((1n << 64n) - 1n);
  return Number((state >> 33n) % BigInt(n));
}
const pick = values => values[below(values.length)];
const two = n => String(below(n)).padStart(2, '0');

const months = ['Jan', 'February', 'mar', 'APR', 'May', 'June', 'jul', 'Augustus', 'Sept', 'oct', 'Nov', 'december', 'Ja', 'Janx'];
const weekdays = ['Mon', 'Tuesday', 'Fri', 'Sun', 'sat'];
const number = () => pick([
  () => `${below(13)}`, () => `${below(32)}`, () => two(32), () => `${below(61)}`, () => `${below(100)}`, () => `${1900 + below(200)}`,
  () => String(below(10000)).padStart(4, '0'), () => `${below(300000)}`, () => '0'.repeat(below(4)) + below(99), () => `${below(1000)}`,
  () => `${below(1e9)}${below(100)}`])();
const clock = () => pick([
  () => `${two(25)}:${two(61)}`, () => `${two(25)}:${two(61)}:${two(61)}`, () => `${below(14)}:${two(60)}`,
  () => `${two(24)}:${two(60)}:${two(60)}.${number()}`, () => '24:00', () => '24:00:00',
  () => `${below(13)}:${two(60)} ${pick(['AM', 'pm', 'Pm', '\u202fPM', 'P.M.'])}`, () => `12:${two(60)} ${pick(['AM', 'PM'])}`,
  () => `${below(30)}::${below(70)}`, () => `${number()}:${number()}`])();
const zone = () => pick([
  'Z', 'z', 'UTC', 'GMT', 'gmt', 'UT', 'EST', 'edt', 'CST', 'CDT', 'MST', 'mdt', 'PST', 'PDT', 'CET', 'IST', 'BST', 'GMT+0100', 'GMT-08:00',
  'UTC+5', 'UTC-0330', '+0100', '-0500', '+01:00', '-5', '+123', '+12345', 'GMT +0100', 'GMT + 01:00', '(CET)', '(x(y)z', '+', '-',
  `GMT+${number()}`, `+${number()}:${number()}`]);
const date = () => pick([
  () => `${number()}/${number()}/${number()}`, () => `${number()}-${number()}-${number()}`, () => `${1900 + below(200)}-${two(14)}-${two(34)}`,
  () => `${1900 + below(200)}/${two(14)}/${two(34)}`, () => `${pick(months)} ${number()}, ${number()}`, () => `${number()} ${pick(months)} ${number()}`,
  () => `${number()}-${pick(months)}-${number()}`, () => `${pick(months)} ${number()}`, () => `${number()} ${pick(months)}`,
  () => `${number()}/${number()}`, number, () => `${number()}.${number()}.${number()}`,
  () => `${pick(['+', '-'])}${String(below(300000)).padStart(6, '0')}-${two(13)}-${two(32)}`, () => `${1900 + below(200)}-${two(13)}`,
  () => `${pick(months)}-${number()}-${number()}`])();
const between = () => pick([' ', ' ', ' ', ', ', '  ', 'T', 't', '-', '/', '.', ':', '', '\t', '\u00a0', '\n', ',']);
const rendering = () => {
  const d = new Date((below(2) ? 1 : -1) * below(2 ** 31) * pick([1, 1000, 100000, 4e6]));
  return Number.isNaN(d.getTime()) ? 'x' : pick([
    () => d.toISOString(), () => d.toUTCString(), () => d.toString(), () => d.toDateString(), () => d.toLocaleString('en-US'),
    () => d.toLocaleDateString('en-US', { dateStyle: 'long' }), () => d.toLocaleString('en-US', { dateStyle: 'full', timeStyle: 'long' }),
    () => d.toLocaleString('en-GB'), () => d.toLocaleString('sv')])();
};
const pieces = () => {
  let text = '';
  for (let left = 1 + below(6); left > 0; left--) {
    text += pick([number, clock, zone, date, () => pick(months), () => pick(weekdays), () => pick(['foo', 'T', 'am', 'PM', 'the']),
      () => pick(['(', ')', '-', '+', '.', ':', '#', "'"])])() + pick([' ', ' ', '', ',']);
  }
  return text;
};
const whole = () => pick([
  () => (below(3) ? '' : pick(weekdays) + pick([' ', ', ', ''])) + date() + (below(3) ? between() + clock() : '') + (below(2) ? '' : pick([' ', ' ', '']) + zone()),
  () => date() + pick(['T', 't', ' ', 'T ']) + clock() + pick(['', 'Z', 'z', '+01:00', '-0500', ' Z', '+24:00', '+0160']),
  () => clock() + between() + date() + (below(2) ? ` ${zone()}` : ''), rendering, pieces])();
const stray = [...' /-:.,()+TZtzAMPapmG0123456789JanEcU\u00e9\u3042[_#"\'\0'];
const damaged = text => {
  const at = below(text.length + 1);
  return pick([
    () => text.slice(0, at) + pick(stray) + text.slice(at), () => text.slice(0, at) + text.slice(at + 1),
    () => text.slice(0, at) + pick(stray) + text.slice(at + 1), () => text.slice(at), () => text.slice(0, at)])();
};

// A rendering's year before the year 100, the year -000000, a fraction of more than nine digits that opens with a zero,
// and an offset of 2^31 seconds or more.
const onPurpose = text => /^(Sun|Mon|Tue|Wed|Thu|Fri|Sat)[ ,].* (-\d{4,}|00\d\d)(?!\d)/.test(text) || text.startsWith('-000000')
  || /\.0\d{9,}/.test(text) || /[+-]\d{6,}:/.test(text);

process.stdout.write(`# ${count} texts, and V8 ${process.versions.v8}'s Date.parse of each at UTC+5. Written by scripts/conformance/web_date_texts.js.\n`);
for (let written = 0; written < count;) {
  let text = whole();
  for (let strokes = below(2) ? 0 : 1 + below(2); strokes > 0; strokes--) text = damaged(text);
  if (text === '' || onPurpose(text)) continue;
  const time = Date.parse(text);
  // Ascii alone, so that no editor or checkout changes a text.
  const line = JSON.stringify([text, Number.isNaN(time) ? null : time]).replace(/[\u007f-\uffff]/g, c => `\\u${c.charCodeAt(0).toString(16).padStart(4, '0')}`);
  process.stdout.write(`${line}\n`);
  written++;
}
