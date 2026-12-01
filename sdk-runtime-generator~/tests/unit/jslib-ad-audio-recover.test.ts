/**
 * 광고 표시 API의 dismissed 이벤트에서 AITAudio.recover('ad')를 부르는지 검증.
 *
 * Android WebView는 광고가 오디오 포커스를 가져가면 재생 중인 HTMLMediaElement를 멈추고 다시 틀지 않는다.
 * 생성기(JSLibGenerator.adDismissedRecoverCode)가 이름 정규식으로 광고 표시 API를 골라
 * onEvent의 dismissed 분기에서 ait-audio.js의 복구를 부르게 한다.
 *
 * - 합성 API로 생성기 출력을 직접 확인한다(대상은 넣고 나머지는 뺀다).
 * - 커밋된 jslib에서도 같은 기대를 확인한다. 정규식이 더는 맞지 않거나 API 이름이 바뀌면 여기서 깨진다.
 */
import { describe, test, expect } from 'vitest';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';
import { JSLibGenerator } from '../../src/generators/jslib.js';
import type { ParsedAPI, ParsedType } from '../../src/types.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ADVERTISING_JSLIB = path.resolve(__dirname, '../../..', 'Runtime/SDK/Plugins/AppsInToss-Advertising.jslib');

const RECOVER_CALL = "window.AITAudio.recover('ad')";

const STRING_TYPE: ParsedType = { name: 'string', kind: 'primitive', raw: 'string' };
const VOID_TYPE: ParsedType = { name: 'void', kind: 'primitive', raw: 'void' };
const OPTIONS_TYPE: ParsedType = {
  name: 'Args',
  kind: 'object',
  raw: 'Args',
  properties: [{ name: 'options', type: STRING_TYPE, optional: false }],
};

/** 최상위 콜백 API (loadFullScreenAd/showFullScreenAd 모양) */
function topLevelAd(name: string): ParsedAPI {
  return {
    name,
    pascalName: name.charAt(0).toUpperCase() + name.slice(1),
    originalName: name,
    category: 'Advertising',
    file: 'test.d.ts',
    parameters: [{ name: 'adGroupId', type: STRING_TYPE, optional: false }],
    returnType: VOID_TYPE,
    isAsync: false,
    hasPermission: false,
    isCallbackBased: true,
    isTopLevelExport: true,
  };
}

/** 네임스페이스 콜백 API (GoogleAdMob.xxxAppsInTossAdMob 모양) */
function namespaceAd(namespace: string, originalName: string): ParsedAPI {
  return {
    name: `${namespace}${originalName.charAt(0).toUpperCase()}${originalName.slice(1)}`,
    pascalName: originalName.charAt(0).toUpperCase() + originalName.slice(1),
    originalName,
    category: 'Advertising',
    file: 'test.d.ts',
    namespace,
    parameters: [{ name: 'args', type: OPTIONS_TYPE, optional: false }],
    returnType: VOID_TYPE,
    isAsync: false,
    hasPermission: false,
    isCallbackBased: true,
    isNamespaceCallbackBased: true,
  };
}

/** 콜백이 없는 일반 동기 API */
function plainApi(name: string): ParsedAPI {
  return {
    name,
    pascalName: name.charAt(0).toUpperCase() + name.slice(1),
    originalName: name,
    category: 'Advertising',
    file: 'test.d.ts',
    parameters: [],
    returnType: STRING_TYPE,
    isAsync: false,
    hasPermission: false,
  };
}

/** jslib 텍스트에서 `__<name>_Internal` 함수 하나의 본문을 잘라 낸다 */
function functionBody(text: string, name: string): string {
  const header = new RegExp(`__${name}_Internal\\s*:\\s*function\\s*\\(`);
  const m = header.exec(text);
  if (!m) throw new Error(`jslib에 __${name}_Internal 함수가 없습니다`);
  const rest = text.slice(m.index + m[0].length);
  const next = /\n\s{4}__\w+_Internal\s*:\s*function/.exec(rest);
  return next ? rest.slice(0, next.index) : rest;
}

async function generate(apis: ParsedAPI[]): Promise<string> {
  const files = await new JSLibGenerator().generate(apis, 'test-tag');
  const content = files.get('AppsInToss-Advertising.jslib');
  if (!content) throw new Error('Advertising jslib가 생성되지 않았습니다');
  return content;
}

describe('광고 표시 API의 오디오 복구 호출 (생성기 출력)', () => {
  test('showFullScreenAd는 dismissed 분기에서 AITAudio.recover를 부른다', async () => {
    const body = functionBody(await generate([topLevelAd('showFullScreenAd')]), 'showFullScreenAd');
    expect(body).toContain("data.type === 'dismissed'");
    expect(body).toContain(RECOVER_CALL);
    expect(body).toMatch(/data\.type === 'dismissed'[^\n]*window\.AITAudio\.recover\('ad'\)/);
  });

  test('GoogleAdMob.showAppsInTossAdMob은 dismissed 분기에서 AITAudio.recover를 부른다', async () => {
    const body = functionBody(
      await generate([namespaceAd('GoogleAdMob', 'showAppsInTossAdMob')]),
      'GoogleAdMobShowAppsInTossAdMob'
    );
    expect(body).toMatch(/data\.type === 'dismissed'[^\n]*window\.AITAudio\.recover\('ad'\)/);
  });

  test('복구 호출은 SendMessage로 이벤트를 넘기는 payload 생성보다 앞에 온다', async () => {
    const body = functionBody(await generate([topLevelAd('showFullScreenAd')]), 'showFullScreenAd');
    expect(body.indexOf(RECOVER_CALL)).toBeGreaterThan(-1);
    expect(body.indexOf(RECOVER_CALL)).toBeLessThan(body.indexOf('var payload = JSON.stringify'));
  });

  test('load 계열 광고 API에는 복구 호출이 없다', async () => {
    const text = await generate([
      topLevelAd('loadFullScreenAd'),
      namespaceAd('GoogleAdMob', 'loadAppsInTossAdMob'),
    ]);
    expect(functionBody(text, 'loadFullScreenAd')).not.toContain('AITAudio');
    expect(functionBody(text, 'GoogleAdMobLoadAppsInTossAdMob')).not.toContain('AITAudio');
  });

  test('광고 표시 API가 아닌 API에는 복구 호출이 없다', async () => {
    const text = await generate([plainApi('getDeviceId'), plainApi('attachBanner'), plainApi('showToast')]);
    expect(text).not.toContain('AITAudio');
  });

  test('같은 파일에서 표시 API 둘만 복구를 부른다', async () => {
    const text = await generate([
      topLevelAd('loadFullScreenAd'),
      topLevelAd('showFullScreenAd'),
      namespaceAd('GoogleAdMob', 'loadAppsInTossAdMob'),
      namespaceAd('GoogleAdMob', 'showAppsInTossAdMob'),
    ]);
    expect(text.split(RECOVER_CALL).length - 1).toBe(2);
  });

  test('이름 정규식에 맞지 않게 바뀐 표시 API는 복구를 받지 못한다(이름 변경 감지용)', async () => {
    const text = await generate([topLevelAd('presentFullScreenAd')]);
    expect(text).not.toContain(RECOVER_CALL);
  });
});

describe('광고 표시 API의 오디오 복구 호출 (커밋된 Advertising.jslib)', () => {
  const text = fs.readFileSync(ADVERTISING_JSLIB, 'utf-8');

  test.each(['showFullScreenAd', 'GoogleAdMobShowAppsInTossAdMob'])('%s는 복구를 부른다', name => {
    expect(functionBody(text, name)).toContain(RECOVER_CALL);
  });

  test('복구를 부르는 함수는 정확히 이 둘뿐이다', () => {
    const withRecover = [...text.matchAll(/(__\w+_Internal)\s*:\s*function/g)]
      .map(m => m[1])
      .filter(fn => functionBody(text, fn.replace(/^__|_Internal$/g, '')).includes(RECOVER_CALL));
    expect(withRecover.sort()).toEqual(['__GoogleAdMobShowAppsInTossAdMob_Internal', '__showFullScreenAd_Internal']);
  });
});
