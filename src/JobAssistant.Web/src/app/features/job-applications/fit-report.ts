import { Component, computed, input } from '@angular/core';
import { Badge, Tone } from '../../shared/badge';
import { FitReport, RequirementAssessment, Verdict } from './application.models';

const VERDICTS: Record<Verdict, { label: string; icon: string; tone: Tone; fill: string }> = {
  Met: { label: 'Met', icon: 'check', tone: 'good', fill: 'bg-good' },
  Partial: { label: 'Partly met', icon: 'contrast', tone: 'warn', fill: 'bg-warn-fill' },
  Missing: { label: 'Missing', icon: 'close', tone: 'bad', fill: 'bg-bad' },
};

/**
 * Explains the score. In the bar, every requirement is as wide as the points it is worth, and filled as far as
 * the points it got, so the filled part of the bar is the score.
 */
@Component({
  selector: 'app-fit-report',
  imports: [Badge],
  templateUrl: './fit-report.html',
})
export class FitReportView {
  readonly report = input.required<FitReport>();
  protected readonly verdicts = VERDICTS;
  protected readonly recommendation = computed(
    () =>
      ({ Strong: 'Strong fit', Possible: 'Possible fit', Weak: 'Weak fit' })[
        this.report().recommendation
      ],
  );

  protected percentage(item: RequirementAssessment): number {
    return (100 * item.points) / item.maxPoints;
  }
}
