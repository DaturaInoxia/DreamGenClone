import { test, expect, Page } from '@playwright/test';

/**
 * Drama engine, full operator flow, against the LIVE model.
 *
 * Every other Drama test in this repo drives the service layer with scripted model output. That cannot see a model that
 * spends its budget on reasoning, a page that throws while rendering a label, or a create button that does nothing. This
 * spec drives the real Blazor UI the operator uses, from an empty create form to a committed step, and screenshots each
 * stage so a failure says WHERE it stopped as well as why.
 *
 * Stages: create form -> Drama engine -> scenario + title -> Drama step -> Create Drama session -> accept genesis ->
 * workspace -> Play step -> committed prose.
 *
 * A live step makes several model calls and takes minutes, so waits are generous by design.
 *
 * Env: E2E_BASE_URL (default http://localhost:5177), E2E_DRAMA_PLAY_TIMEOUT (default 600000 ms).
 */

const BASE_URL = process.env.E2E_BASE_URL ?? 'http://localhost:5177';
const PLAY_TIMEOUT = Number(process.env.E2E_DRAMA_PLAY_TIMEOUT ?? 600_000);
const STEPS = Number(process.env.E2E_DRAMA_STEPS ?? 3);

test.setTimeout(PLAY_TIMEOUT + 300_000);

// A live step takes minutes and each retry creates a real session, so one attempt per run is deliberate: a retry would
// spend ten more minutes and leave another session behind.
test.describe.configure({ retries: 0 });

const shot = async (page: Page, name: string) =>
  page.screenshot({ path: `test-results/${name}.png`, fullPage: true });

const playButton = (page: Page) => page.getByRole('button', { name: 'Play step' });
const runningIndicator = (page: Page) => page.getByText('Running step', { exact: false });
const transcriptEntry = (page: Page) => page.locator('.drama-transcript-entry');
const failureBanners = (page: Page) => page.locator('.alert-danger, .alert-warning');

test('creates a Drama session, accepts genesis, and plays one step', async ({ page }) => {
  await page.goto(`${BASE_URL}/roleplay/create`);
  await shot(page, 'drama-01-create');

  // Stage 1: choose the Drama engine. This replaces the legacy theme step with the Drama options.
  const dramaRadio = page.locator('#engine-drama');
  await expect(dramaRadio).toBeVisible({ timeout: 30_000 });
  await dramaRadio.check();
  await shot(page, 'drama-02-engine');

  // Stage 2: scenario and title.
  const scenarioSelect = page.locator('select.form-select').first();
  await expect(scenarioSelect).toBeVisible({ timeout: 30_000 });
  // Only a scenario with a Drama setup can start a Drama session; the others fail fast with DRAMA-CFG-001.
  await scenarioSelect.selectOption({ label: 'The Party' });

  const titleInput = page.locator('input.form-control').first();
  await titleInput.fill(`E2E Drama ${Date.now()}`);
  await shot(page, 'drama-03-scenario');

  // Stage 3: into the Drama step.
  const next = page.getByRole('button', { name: 'Next' }).first();
  if (await next.isVisible().catch(() => false)) {
    await expect(next).toBeEnabled({ timeout: 30_000 });
    await next.click();
  }

  const createDrama = page.getByRole('button', { name: 'Create Drama session' });
  await expect(createDrama).toBeVisible({ timeout: 60_000 });
  await shot(page, 'drama-04-drama-step');

  // The arrangement deliberately has no default, so the operator must state one. The label carries no `for`, so it is
  // addressed by its own text and the input that follows it.
  const arrangement = page.locator('label:text-is("Arrangement") + input');
  await expect(arrangement).toBeVisible({ timeout: 30_000 });
  await arrangement.fill('All four are at the party; nobody has said anything yet.');

  await shot(page, 'drama-05-before-create');
  await expect(createDrama).toBeEnabled({ timeout: 30_000 });
  await createDrama.click();

  // Stage 4: the genesis review. The create form requests Review mode, so this page always renders; waiting for the
  // button is what proves the draft was built.
  const accept = page.getByRole('button', { name: 'Accept and start' });
  await expect(accept).toBeVisible({ timeout: 240_000 });
  await shot(page, 'drama-06-genesis');
  await expect(accept).toBeEnabled({ timeout: 60_000 });
  await accept.click();

  // Stage 5: the workspace.
  await expect(playButton(page)).toBeVisible({ timeout: 120_000 });
  await shot(page, 'drama-07-workspace');

  const repin = page.getByRole('button', { name: 'Re-pin to the current catalog' });
  if (await repin.isVisible().catch(() => false)) {
    await repin.click();
    await expect(repin).toBeHidden({ timeout: 120_000 });
  }

  await expect(playButton(page)).toBeEnabled({ timeout: 120_000 });

  // Three steps, not one: a step that passes at beat 1 can still be rejected at beat 3 by a contract the render never
  // satisfies, and that is exactly the failure this harness is here to catch.
  for (let step = 1; step <= STEPS; step++) {
    const before = await transcriptEntry(page).count();
    await playButton(page).click();
    await shot(page, `drama-08-playing-${step}`);

    // The elapsed ticker proves the attempt started; waiting for it to clear makes this a real wait, not a fixed sleep.
    await expect(runningIndicator(page)).toBeVisible({ timeout: 90_000 });
    await expect(runningIndicator(page)).toBeHidden({ timeout: PLAY_TIMEOUT });

    const after = await transcriptEntry(page).count();
    if (after <= before) {
      const banners = (await failureBanners(page).allTextContents())
        .map((text) => text.replace(/\s+/g, ' ').trim())
        .join('\n---\n');
      await shot(page, `drama-09-failed-step-${step}`);
      throw new Error(`Step ${step} committed no prose. Banners:\n${banners || '(none)'}`);
    }

    await expect(transcriptEntry(page).first()).not.toBeEmpty();
    await shot(page, `drama-10-committed-${step}`);
  }
});
