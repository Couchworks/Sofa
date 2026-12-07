const features = 'projects|workItems|inbox|runners|team|admin|usage'
const checked = '^(?:src|test/planted)/'

module.exports = {
  forbidden: [
    {
      name: 'only-query-modules-reach-the-api-client',
      severity: 'error',
      from: { path: checked, pathNot: ['/queries\\.ts$', `${checked}(live|auth)/`] },
      to: { path: '^src/api/client\\.ts$' },
    },
    {
      name: 'a-feature-reaches-only-the-public-modules-of-another',
      severity: 'error',
      from: { path: `${checked}(${features})/` },
      to: {
        path: `^src/(${features})/[^/]+\\.ts$`,
        pathNot: ['^src/$1/', '/(queries|words)\\.ts$'],
      },
    },
    {
      name: 'only-the-entry-reaches-the-route-tree',
      severity: 'error',
      from: { path: checked, pathNot: ['^src/main\\.tsx$', '^src/shell/', '^src/test/'] },
      to: { path: '^src/shell/(routes|router)\\.tsx?$' },
    },
    {
      name: 'components-reach-no-feature',
      severity: 'error',
      from: { path: `${checked}components/` },
      to: { path: `^src/(${features}|shell|live|auth)/` },
    },
  ],
  options: {
    doNotFollow: { path: 'node_modules' },
    tsPreCompilationDeps: true,
    tsConfig: { fileName: 'tsconfig.app.json' },
    enhancedResolveOptions: { extensions: ['.ts', '.tsx', '.d.ts', '.js'] },
  },
}
