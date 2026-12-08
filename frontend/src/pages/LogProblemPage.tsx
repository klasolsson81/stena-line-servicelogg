import { BottomActions } from '../components/BottomActions';
import { buttonClassName } from '../components/button';
import { Page } from '../components/Page';

export function LogProblemPage() {
  return (
    <Page title="Logga problem">
      <p className="text-text-muted">Vyn byggs i US-1.1 (#74).</p>
      <BottomActions>
        <button type="submit" disabled className={`${buttonClassName('primary')} w-full md:w-auto`}>
          Spara problem
        </button>
      </BottomActions>
    </Page>
  );
}
