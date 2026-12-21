// All tasks and both observations stay readable with scripting disabled.
'use strict';
const tools = document.querySelector('.tools');
const theme = document.querySelector('.theme');
const search = document.getElementById('search');
const matches = document.getElementById('matches');
const statusLine = matches.querySelector('p');
const topics = Array.from(matches.querySelectorAll('a'));
const scheme = window.matchMedia('(prefers-color-scheme: dark)');
function setTheme(value) {
  const manual = value === 'dark' || value === 'light';
  const dark = manual ? value === 'dark' : scheme.matches;
  document.documentElement.dataset.theme = dark ? 'dark' : 'light';
  theme.textContent = dark ? 'Light' : 'Dark';
  theme.setAttribute('aria-label', dark ? 'Light theme' : 'Dark theme');
}
let mode = null;
try {
  const saved = localStorage.getItem('waymark.theme');
  if (saved === 'light' || saved === 'dark') mode = saved;
} catch { mode = null; }
setTheme(mode);
theme.addEventListener('click', () => {
  mode = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark';
  setTheme(mode);
  try { localStorage.setItem('waymark.theme', mode); } catch { /* Session only. */ }
});
scheme.addEventListener('change', () => setTheme(mode));

function filter() {
  const words = search.value.toLowerCase().trim().split(/\s+/);
  let count = 0;
  for (const link of topics) {
    const title = link.textContent.toLowerCase();
    link.hidden = !words.every(word => title.includes(word));
    if (!link.hidden) count += 1;
  }
  statusLine.textContent = count ? (count === 1 ? '1 topic' : count + ' topics') : 'No matching topics. Try “heading”.';
  matches.hidden = false;
}
search.addEventListener('input', filter);
search.addEventListener('focus', filter);
search.addEventListener('click', filter);
search.addEventListener('keydown', event => {
  if (event.key === 'ArrowDown' || event.key === 'Enter') {
    event.preventDefault();
    filter();
    const first = topics.find(link => !link.hidden);
    if (event.key === 'Enter') first?.click();
    else first?.focus();
  }
});
matches.addEventListener('click', () => { matches.hidden = true; });
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && !matches.hidden) {
    event.preventDefault();
    search.focus();
    matches.hidden = true;
  }
});
function outside(event) {
  if (!matches.contains(event.target) && !event.target.closest('.search')) matches.hidden = true;
}
document.addEventListener('focusin', outside);
document.addEventListener('click', outside);
tools.hidden = false;

const picker = document.querySelector('.switch');
if (picker) {
  const choices = Array.from(picker.querySelectorAll('button'));
  const select = selected => {
    for (const button of choices) {
      const panel = document.getElementById(button.getAttribute('aria-controls'));
      panel.hidden = button !== selected;
      panel.querySelector('h3').hidden = true;
      button.setAttribute('aria-pressed', String(button === selected));
    }
  };
  for (const button of choices) button.addEventListener('click', () => select(button));
  select(choices[0]);
  picker.hidden = false;
}
