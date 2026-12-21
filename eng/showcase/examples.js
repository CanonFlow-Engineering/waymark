// These are snapshots of the pinned example inputs, independent of the site build commit.
const waymark = '35d1428bfc1776f72483e5f84f86ca8611765bbe';
const loupe = '37d443ad74750a5d9f2cd08d16addd70a9d868d0';
const page = 'tests/fixtures/guide.md';
export const examples = Object.freeze([
  {name:'paths', revision:waymark, page, headings:false, exit:2,
    digest:'95fcf0aefb18c384b8e424d510c04aac5cd81619f55a3af25b1bc25b8c6e8ee7'},
  {name:'headings', revision:waymark, page, headings:true, exit:0,
    digest:'c9b39005e75b25703b0b24297eb946ecaa08b4dce18f48b39b2cd7f8e42bec96'},
  {name:'loupe', revision:loupe, page:'README.md', headings:true, exit:1,
    digest:'d4cb8f1b2fe38822930cb50cb2477bb3c34f7e86d205b9f269394a67d089f2c4'}
].map(item => Object.freeze(item)));

export function matchesRun(item, status, digest) {
  return status === item.exit && digest === item.digest;
}

export function acceptsMap(spec) {
  const repo = spec?.meta?.repository;
  return spec?.diagram_type === 'architecture' &&
    repo?.url === 'git@github.com:CanonFlow-Engineering/waymark.git' && repo.revision === waymark &&
    Array.isArray(spec.components) && ['Cli','Core'].every(role =>
      spec.components.some(c => c?.id === 'Waymark_' + role && c.label === 'Waymark.' + role)) &&
    Array.isArray(spec.connections) && spec.connections.some(c =>
      c?.from === 'Waymark_Cli' && c.to === 'Waymark_Core' && c.label === 'invokes');
}
