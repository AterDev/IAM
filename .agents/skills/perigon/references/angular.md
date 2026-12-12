# Angular Reference

适用于 IAM 的 Angular 管理台与 OIDC 示例。当前 package.json 将 Angular、CLI、Build、Material/CDK 固定为 22.3.0；每次仍应检查目标应用自己的 package.json、锁文件与 angular.json。

## When to use

- Build CRUD pages, forms, routes, shared components, and Material-based layouts.
- Generate typed request clients from backend OpenAPI through Perigon.
- Implement or review frontend changes in a Perigon-based project.
- When editing Angular files: component, template, route, form, Material UI, signals, i18n, generated request client

## Project structure

```sh
src/ClientApp/WebApp/
  ├── main.ts
  ├── app/
  │   ├── app.config.ts
  │   ├── app.routes.ts
  │   ├── layout/
  │   ├── pages/
  │   ├── modules/
  │   │   ├── share/          # 打包的基础依赖，供所有业务模块复用
  │   │   │   ├── components/
  │   │   │   ├── pipe/
  │   │   │   ├── auth.guard.ts
  │   │   │   ├── custom-paginator-intl.ts
  │   │   │   └── i18n-keys.ts
  │   │   └── {module}/       # 业务前端模块；按业务边界独立拆分
  │   └── services/
  ├── assets/i18n/
  ├── environments/
  ├── styles/
  └── proxy.conf.json
```

`src/Services/FrontSampleService` 是独立的 OIDC 示例应用，结构较精简，使用 `src/app/shared`；不要把管理台的模块约定机械套用到该示例。

## Core rules

- 组件默认standalone模式，默认拆分成html/scss/ts文件.
- UI 优先使用 Angular Material；样式优先复用现有样式`styles.scss`及`theme.scss`，布局使用Bootstrap flex，避免使用row&col，避免内联样式。
- 状态优先使用 signals、async pipe 或框架推荐响应式写法；模板中避免调用复杂函数。
- 表单使用 Typed Reactive Forms；在 FormGroup 内优先用 `[formControl]` + getter，不优先使用 `formControlName`。
- 在管理台从 `src/app/modules/share/i18n-keys` 引用 `I18N_KEYS` 并暴露给使用翻译键的组件。在模板使用 `i18nKeys.common.save | translate`；调用 `TranslateService` 时使用 `translate.instant(this.i18nKeys.common.save)`。不要硬编码或动态拼接翻译键。
- Keep generated request contracts untouched and regenerate them when the backend changes.
- Avoid inline styles and prefer shared styles / Material tokens.
- 管理台共享前端基础能力放在 `src/app/modules/share`；不要另建平行的 `src/app/share`。独立示例可按其当前 `src/app/shared` 结构维护。

## 前端模块拆分

- 以业务能力划分顶层目录 `src/app/modules/<module>/`。模块内按工作流或用例组织页面，列表、详情、编辑器和仅该用例使用的组件就近存放；可独立导航、查询或保存的工作流应有各自的页面或功能组件，分别管理加载、表单与错误状态。
- 新模块用 `<module>.routes.ts` 导出 `Routes`，由入口 `src/app/app.routes.ts` 使用 `loadChildren` 懒加载；模块内优先使用 standalone 组件，页面需要独立加载时使用 `loadComponent`。模板当前仅提供共享模块时，新增业务模块仍应遵守该入口路由约定。
- App Shell 负责登录、布局和模块入口。业务路由声明特定权限守卫，侧栏菜单同步路径、访问码和对应角色，最终权限由后端校验。
- 业务模块通过共享能力和生成客户端访问依赖，避免直接引用其他模块的页面、表单或私有状态。通用守卫、选择器和组件放 `modules/share`，业务专用的状态和封装留在所属模块。
- 管理台 IAM 与 User Center 页面按现有模块目录拆分；核对路由、`src/assets/menus.json`、中英文 i18n、生成客户端及权限码之间的一致性。

## Angular 升级与 Agent Skills

- 升级前查看 [Angular 版本兼容表](https://angular.dev/reference/versions) 和 [升级指南](https://angular.dev/update-guide)。同步 Framework、CLI、Build、Material/CDK、TypeScript 和 lockfile，运行 CLI migrations，并核对 Markdown、翻译、测试等第三方包的 peer dependencies。验证冻结锁文件安装、生产构建和受影响的浏览器流程。
- [Angular Agent Skills](https://angular.dev/ai/agent-skills) 的 `angular-developer` 可按需补充 Angular API、Signals、路由、表单和可访问性用法。新建独立 Angular 应用时再参考 `angular-new-app`；当前管理台和示例的模块目录、Material、i18n 与生成客户端规范以本仓库为准。

## 页面组件和UX指南

根据数据结构选择合适的Material组件进行展示和交互，如：

- 在筛选组件中对 类别、枚举、目录等数据不多的，使用`mat-select`，以进行选择。
- 在筛选组件中对 用户或其他列表选择时，使用`Autocomplete`，以支持搜索和选择。
- 在列表的筛选页面，筛选控件通常与添加按钮放到同一行，并垂直对齐(align-items-center)，此时`<mat-form-field>`要添加`subscriptSizing="dynamic"`。
- 不要使用浏览器的弹窗提示，而是使用material dialog实现，弹窗要有适合的宽度和长度，通常长度不超过`96vh`，宽度不超过`900px`，最小宽度一般在`400px`.

在UX设计中，要遵循：

- 视觉体验交互良好。如使用不同颜色和风格标记组件或按钮。如删除要添加`error`class。
- 遵循整体的主题设计，不要自己添加自定义字体颜色。

## Recommended workflow

1. Generate or refresh request clients from backend OpenAPI through Perigon.
2. Create the page or component structure.
3. Configure route/menu(`menus.json`) and shared UI pieces.
4. Implement the TS / HTML / SCSS logic and validate the interaction states.
5. Run `pnpm build` (and optionally `pnpm start`) to verify the result.

## UX and validation checklist

- Check layout density, empty / loading / error states, and responsive behavior.
- Prefer Material components and existing theme styles over custom visual overrides.
- Keep user-visible strings in i18n and avoid hard-coded text.

## Verification

- Run `pnpm build` after frontend changes.
- Prefer `pnpm start` for live validation when the page is non-trivial.

管理台业务页面归 `src/app/modules/iam` 或 `src/app/modules/user-center`，分别使用 `iam` 和 `userCenter` 语言节点。迁移后在 `src/ClientApp/WebApp` 执行 `node scripts/check-module-i18n.js` 和 `pnpm build`。
