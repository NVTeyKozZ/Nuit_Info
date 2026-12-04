import { expect, it } from 'vitest';
import configuration from '../../vitest.config.js';

it('mesure la couverture de tout le JavaScript du site', () => {
  expect(configuration.test.coverage.include).toContain('public/*.js');
});
