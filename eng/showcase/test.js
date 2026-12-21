import test from 'node:test';
import assert from 'node:assert/strict';
import {examples, matchesRun, acceptsMap} from './examples.js';

test('each observation binds bytes and exit to the specific run', () => {
  for (const item of examples) {
    assert.equal(matchesRun(item, item.exit, item.digest), true);
    assert.equal(matchesRun(item, 3, item.digest), false);
    for (const other of examples.filter(candidate => candidate !== item)) {
      assert.equal(matchesRun(item, item.exit, other.digest), false);
    }
    assert.equal(matchesRun(item, item.exit, ''), false);
  }
  assert.equal(examples.length, 3);
  assert.deepEqual(examples.map(item => item.exit), [2,0,1]);
});

test('omit unrecognized, stale and unrelated Loupe specifications', () => {
  const revision = examples[0].revision;
  const url = 'git@github.com:CanonFlow-Engineering/waymark.git';
  const artifact = {meta: {repository: {url,revision}},diagram_type:'architecture',
    components:[{id:'Waymark_Cli',label:'Waymark.Cli'},{id:'Waymark_Core',label:'Waymark.Core'}],
    connections:[{from:'Waymark_Cli',to:'Waymark_Core',label:'invokes'}]};
  assert.equal(acceptsMap(artifact), true);
  for(const bad of [null, {}, {...artifact,connections:[]}, {...artifact,components:[]},
    {...artifact,diagram_type:'flow'}, {...artifact,meta:{repository:{url,revision:examples[2].revision}}},
    {...artifact,meta:{repository:{url:'other',revision}}}]) assert.equal(acceptsMap(bad), false);
});
