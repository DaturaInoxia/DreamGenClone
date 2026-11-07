import { test, expect, Page } from '@playwright/test';

/**
 * Regression guard for the session list's buttons.
 *
 * The page used to prerender every button and then spend seconds loading full sessions before the
 * interactive circuit attached. A click during that window was a silent no-op, and navigating away
 * during it could kill the circuit outright. These tests click once, with no retry loop: a button
 * that is visible must already be wired.
 *
 * Env: E2E_BASE_URL (default http://localhost:5177).
 */

const BASE_URL = process.env.E2E_BASE_URL ?? 'http://localhost:5177';
const LIST_URL = `${BASE_URL}/roleplay/sessions`;

const deleteButtons = (page: Page) => page.locator('button', { hasText: /^Delete$/ });
const confirmButton = (page: Page) => page.locator('button', { hasText: 'Confirm Delete' });
const cancelButton = (page: Page) => page.getByRole('button', { name: /^Cancel$/ }).first();
const refreshButton = (page: Page) => page.getByRole('button', { name: /Refresh/ });
const createButton = (page: Page) => page.getByRole('button', { name: 'Create Session' });

function captureErrors(page: Page): string[] {
  const errors: string[] = [];
  page.on('pageerror', error => errors.push(`[pageerror] ${error.message}`));
  page.on('console', message => {
    if (message.type() === 'error') {
      errors.push(`[console] ${message.text()}`);
    }
  });
  return errors;
}

async function openList(page: Page): Promise<void> {
  await page.goto(LIST_URL);
  await expect(deleteButtons(page).first()).toBeVisible({ timeout: 60000 });
}

test.describe('Role-play sessions list — button responsiveness', () => {
  test('a row button responds on the first click', async ({ page }) => {
    const errors = captureErrors(page);
    await openList(page);

    // No probe/retry: this first click must open the inline confirm. The old prerendered page
    // swallowed exactly this click while the full-session load was still running.
    await deleteButtons(page).first().click();
    await expect(confirmButton(page)).toBeVisible({ timeout: 5000 });

    await cancelButton(page).click();
    await expect(confirmButton(page)).toBeHidden();
    expect(errors).toEqual([]);
  });

  test('refresh completes and the next click still works', async ({ page }) => {
    const errors = captureErrors(page);
    await openList(page);

    await refreshButton(page).click();
    await expect(refreshButton(page)).toBeEnabled({ timeout: 20000 });

    // A silent circuit failure after the refresh would leave this click dead.
    await deleteButtons(page).first().click();
    await expect(confirmButton(page)).toBeVisible({ timeout: 5000 });
    await cancelButton(page).click();

    expect(errors).toEqual([]);
  });

  test('create and back keep the list interactive', async ({ page }) => {
    const errors = captureErrors(page);
    await openList(page);

    await createButton(page).click();
    await expect(page).toHaveURL(/\/roleplay\/create$/, { timeout: 10000 });

    await page.goBack();
    await expect(deleteButtons(page).first()).toBeVisible({ timeout: 60000 });
    await deleteButtons(page).first().click();
    await expect(confirmButton(page)).toBeVisible({ timeout: 5000 });
    await cancelButton(page).click();

    expect(errors).toEqual([]);
  });
});
