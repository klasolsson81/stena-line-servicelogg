import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';

export function CloseProblemPage() {
  return (
    <Page title="Stäng problem">
      <p className="text-text-muted">Vyn byggs i US-2.1 (#78).</p>
      <BottomActions>
        <button type="submit" disabled className={`${buttonClassName('primary')} w-full md:w-auto`}>
          Stäng problem
        </button>
      </BottomActions>
    </Page>
  );
}
