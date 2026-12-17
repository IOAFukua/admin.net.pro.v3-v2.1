/**
 * SM2 加密
 * 使用 sm-crypto-v2 库进行 SM2 加密
 */
import { sm2 } from 'sm-crypto-v2';

// 默认公钥（与后端保持一致）
const defaultPublicKey =
  '04851D329AA3E38C2E7670AFE70E6E70E92F8769CA27C8766B12209A0FFBA4493B603EF7A0B9B1E16F0E8930C0406EA0B179B68DF28E25334BDEC4AE76D907E9E9';

export function encryptSM2(data: string): string {
  try {
    // 获取公钥，如果环境变量中没有则使用默认公钥
    const publicKey = import.meta.env.VITE_SM_PUBLIC_KEY || defaultPublicKey;

    // 使用 SM2 加密
    const encrypted = sm2.doEncrypt(data, publicKey, 1);

    return encrypted;
  } catch (error) {
    console.error('SM2 加密失败:', error);
    // 降级处理：使用 base64 编码
    if (typeof window !== 'undefined' && window.btoa) {
      return window.btoa(data);
    }
    // Node.js 环境
    if (typeof Buffer !== 'undefined') {
      return Buffer.from(data).toString('base64');
    }
    // 降级处理
    return data;
  }
}
