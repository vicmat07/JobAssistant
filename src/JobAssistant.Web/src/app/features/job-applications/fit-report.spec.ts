import { TestBed } from '@angular/core/testing';
import { RequirementAssessment } from './application.models';
import { FitReportView } from './fit-report';

const requirement = (changes: Partial<RequirementAssessment>): RequirementAssessment => ({
  requirement: 'C#',
  type: 'Required',
  verdict: 'Met',
  explanation: 'Because',
  evidence: [],
  points: 3,
  maxPoints: 3,
  ...changes,
});

describe('FitReportView', () => {
  it('fills the bar according to the points and shows the evidence', async () => {
    const fixture = TestBed.createComponent(FitReportView);
    fixture.componentRef.setInput('report', {
      fitScore: 64,
      recommendation: 'Possible',
      summary: 'Meets 1 of 2',
      requirements: [
        requirement({ evidence: [{ source: 'Experience', text: 'Built APIs' }] }),
        requirement({ requirement: 'Azure', verdict: 'Partial', points: 1.5 }),
        requirement({
          requirement: 'Go',
          type: 'Optional',
          verdict: 'Missing',
          points: 0,
          maxPoints: 1,
        }),
      ],
    });
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    const blocks = [...element.querySelectorAll<HTMLElement>('[title]')];
    expect(blocks.map((x) => x.style.flexGrow)).toEqual(['3', '3', '1']);
    expect(blocks.map((x) => (x.firstElementChild as HTMLElement).style.width)).toEqual([
      '100%',
      '50%',
      '0%',
    ]);
    expect(element.querySelector('blockquote')?.textContent).toContain('Built APIs');
    expect(element.textContent).toContain('Partly met');
  });
});
