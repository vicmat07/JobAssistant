import { HttpErrorResponse } from '@angular/common/http';
import { describeError } from './describe-error';

describe('describeError', () => {
  it('lists validation messages once', () => {
    const errors = {
      'Skills[0].Name': ['Enter a name.'],
      'Skills[1].Name': ['Enter a name.'],
      Name: ['Too long.'],
    };

    expect(
      describeError(new HttpErrorResponse({ status: 400, error: { title: 'x', errors } })),
    ).toBe('Enter a name. Too long.');
  });

  it('uses the explanation of the API', () => {
    expect(
      describeError(new HttpErrorResponse({ status: 409, error: { detail: 'Already decided.' } })),
    ).toBe('Already decided.');
  });

  it('explains that the API is not running', () => {
    expect(describeError(new HttpErrorResponse({ status: 0 }))).toContain('cannot be reached');
  });
});
