// Build a portable snapshot with the existing Waymark executable and local Git objects.
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {copyFileSync, lstatSync, mkdirSync, readFileSync, rmSync, writeFileSync} from 'node:fs';
import {dirname, join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {acceptsMap, examples, matchesRun} from './examples.js';

const here = dirname(fileURLToPath(import.meta.url));
const args = process.argv.slice(2);
if (args.length < 2 || args.length > 3 || args.some(value => !value.trim())) {
  throw new Error('Usage: node build.js LOUPE_CHECKOUT NEW_DIRECTORY [OVERVIEW_SPEC]');
}
const [loupe, output, spec] = args.map(name => resolve(name));
const waymark = resolve(here, '../..');
const hash = bytes => createHash('sha256').update(bytes).digest('hex');
const load = name => readFileSync(join(here, name), 'utf8');
const put = (name, content) => writeFileSync(join(output, name), content, {flag:'wx'});

function invoke(argv) {
  const run = spawnSync('waymark', argv, {cwd:waymark, timeout:120000, maxBuffer:1024*1024});
  if (run.error || run.signal) throw new Error('Waymark did not finish', {cause:run.error});
  return run;
}

// Only display the reviewed relationship. Never put arbitrary map content in a page.
function mapNote(path) {
  if (!path) return 'No map supplied. The explanation below works on its own.';
  try {
    if (lstatSync(path).isFile()) {
      const bytes = readFileSync(path);
      if (hash(bytes) === 'ef128d524ec9780206e983dcb7cbf4a431aec6f82fed8166799b3c3408e3f317' &&
          acceptsMap(JSON.parse(bytes.toString('utf8')))) {
        return '<strong>Waymark.Cli → Waymark.Core</strong> · Confirmed in the Loupe map for 35d1428.';
      }
    }
  } catch (error) {
    if (!['ENOENT','EACCES','ENOTDIR'].includes(error.code)) throw error;
  }
  return 'Map omitted. Its identity or contents could not be verified.';
}

function generate() {
  for (const item of examples) {
    const repo = item.name === 'loupe' ? loupe : waymark;
    const flags = ['check','--repo',repo,'--revision',item.revision,'--page',item.page];
    if (item.headings) flags.push('--headings');
    const run = invoke(flags);
    if (!matchesRun(item, run.status, hash(run.stdout))) {
      throw new Error('Unexpected result for ' + item.name + '. Check the tool and pinned Git objects.');
    }
    put(item.name + '.json', run.stdout);
  }
  for (const format of ['html','docx','pdf']) {
    const file = join(output,'manual.' + format);
    if (invoke(['manual','--output',file]).status !== 0 || !lstatSync(file).isFile()) {
      throw new Error('Export failed for ' + format);
    }
  }
  if (hash(readFileSync(join(output,'manual.html'))) !==
      'bdf7404de84499f79dad60ac35a86ad64d7699a1213c7d6cfa327aa36b206731') {
    throw new Error('The manual changed. Review its task links and recheck the example snapshot.');
  }
  for (const asset of ['style.css','reader.js','trail.svg','lens.svg']) {
    copyFileSync(join(here,asset), join(output,asset));
  }
  const map = mapNote(spec);
  for (const [page,name,revision] of [['index','Waymark',examples[0].revision],['loupe','Loupe',examples[2].revision]]) {
    const content = load(name.toLowerCase() + '.fragment').replace('@@MAP@@',map);
    const html = load('guide.template').replaceAll('@@NAME@@',name)
      .replace('@@WAYMARK@@', page === 'index' ? 'aria-current="page"' : '')
      .replace('@@LOUPE@@', page === 'loupe' ? 'aria-current="page"' : '')
      .replace('@@CONTENT@@',content).replaceAll('@@REV@@',revision);
    if(html.includes('@@')) throw new Error('Unresolved template');
    put(page + '.html',html);
  }
}
mkdirSync(output);
try {
  generate();
} catch (error) {
  rmSync(output, {recursive:true,force:true});
  throw error;
}
