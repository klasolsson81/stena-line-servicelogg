import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';

export function HandoverNotePage() {
  return (
    <Page title="Skriv överlämningsanteckning">
      <p className="text-text-muted">Vyn byggs i US-2.2 (#79).</p>
      <BottomActions>
        <button type="submit" disabled className={`${buttonClassName('primary')} w-full md:w-auto`}>
          Spara anteckning
        </button>
      </BottomActions>
    </Page>
  );
}
