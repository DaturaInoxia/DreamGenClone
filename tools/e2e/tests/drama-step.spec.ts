import { test, expect, Page } from '@playwright/test';

/**
 * Drama engine, end to end, against the LIVE model.
 *
 * Every other Drama test in this repo drives the service layer with scripted model output, which cannot see a model
 * that reasons, a model that ignores its thinking flag, or a page that throws while rendering labels. This spec drives
 * the real Blazor UI the operator uses and waits for a real step, so those failures surface here instead of in their
 * browser.
 *
 * Flow:
 *   1. Open the Drama workspace for a session.
 *   2. If the session pinned superseded catalog versions, take the offered re-pin.
 *   3. Click Play step.
 *   4. Wait for the elapsed ticker to appear (the step really started) and then to clear (it really finished).
 *   5. Require committed prose in the transcript, or fail with the engine's own reason and a screenshot.
 *
 * A live step makes several model calls and can take minutes, so the timeout is generous rather than tight.
 *
 * Env:
 *   E2E_BASE_URL            default http://localhost:5177
 *   E2E_DRAMA_SESSION_ID    default c79d0988-ec75-4a67-ae14-d7b532a95ffb
 *   E2E_DRAMA_PLAY_TIMEOUT  default 600000 ms
 */

const BASE_URL = process.env.E2E_BASE_URL ?? 'http://localhost:5177';
const SESSION_ID = process.env.E2E_DRAMA_SESSION_ID ?? 'c79d0988-ec75-4a67-ae14-d7b532a95ffb';
const PLAY_TIMEOUT = Number(process.env.E2E_DRAMA_PLAY_TIMEOUT ?? 600_000);

test.setTimeout(PLAY_TIMEOUT + 180_000);

const runningIndicator = (page: Page) => page.getByText('Running step', { exact: false });
const playButton = (page: Page) => page.getByRole('button', { name: 'Play step' });
const repinButton = (page: Page) => page.getByRole('button', { name: 'Re-pin to the current catalog' });
const transcriptEntry = (page: Page) => page.locator('.drama-transcript-entry');
const failureCode = (page: Page) => page.locator('.drama-failure-code');

/** The banner text for the last rejection, so a failure reports the engine's own reason. */
async function describeFailure(page: Page): Promise<string> {
  const count = await failureCode(page).count();
  if (count === 0) {
    return 'no failure banner was shown and no prose was committed';
  }

  const banners = await page.locator('.alert').allTextContents();
  return banners.map((text) => text.replace(/\s+/g, ' ').trim()).join('\n---\n');
}

test('a Drama step commits prose against the live model', async ({ page }) => {
  await page.goto(`${BASE_URL}/drama/session/${SESSION_ID}`);

  // A session pins its catalog at creation, so content changes since then leave it on superseded versions. The page
  // offers the re-pin in that case; take it, because a pinned-but-stale session cannot play.
  if (await repinButton(page).isVisible().catch(() => false)) {
    await repinButton(page).click();
    await expect(repinButton(page)).toBeHidden({ timeout: 120_000 });
  }

  await expect(playButton(page)).toBeEnabled({ timeout: 120_000 });
  await playButton(page).click();

  // The elapsed ticker proves the new attempt started; waiting for it to clear is what makes this a real wait rather
  // than a fixed sleep.
  await expect(runningIndicator(page)).toBeVisible({ timeout: 60_000 });
  await expect(runningIndicator(page)).toBeHidden({ timeout: PLAY_TIMEOUT });

  const entries = await transcriptEntry(page).count();
  if (entries === 0) {
    const reason = await describeFailure(page);
    await page.screenshot({ path: 'test-results/drama-step-failure.png', fullPage: true });
    throw new Error(`The step committed no prose.\n${reason}`);
  }

  await expect(transcriptEntry(page).first()).not.toBeEmpty();
  await page.screenshot({ path: 'test-results/drama-step-ok.png', fullPage: true });
});
