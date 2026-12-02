import { expect, test } from 'vitest'
import { hostsOf } from './packageHosts'

test('package hosts are read one a line, trimmed, with empty lines left out', () => {
  expect(hostsOf(' npm.example.com \n\n  pkgs.example.org\n ')).toEqual(['npm.example.com', 'pkgs.example.org'])
  expect(hostsOf('')).toEqual([])
})
