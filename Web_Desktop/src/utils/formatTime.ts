/**
 * 时间日期转换
 * @param date 当前时间，new Date() 格式
 * @param format 需要转换的时间格式字符串
 * @description format 字符串随意，如 `YYYY-mm、YYYY-mm-dd`
 * @description format 季度："YYYY-mm-dd HH:MM:SS QQQQ"
 * @description format 星期："YYYY-mm-dd HH:MM:SS WWW"
 * @description format 几周："YYYY-mm-dd HH:MM:SS ZZZ"
 * @description format 季度 + 星期 + 几周："YYYY-mm-dd HH:MM:SS WWW QQQQ ZZZ"
 * @returns 返回拼接后的时间字符串
 */
export function formatDate(date: Date, format: string): string {
  let we = date.getDay(); // 星期
  let z = getWeek(date); // 周
  let qut = Math.floor((date.getMonth() + 3) / 3).toString(); // 季度
  const opt: { [key: string]: string } = {
    'Y+': date.getFullYear().toString(), // 年
    'm+': (date.getMonth() + 1).toString(), // 月(月份从0开始，要+1)
    'd+': date.getDate().toString(), // 日
    'H+': date.getHours().toString(), // 时
    'M+': date.getMinutes().toString(), // 分
    'S+': date.getSeconds().toString(), // 秒
    'q+': qut, // 季度
  };
  // 中文数字 (星期)
  const week: { [key: string]: string } = {
    '0': '日',
    '1': '一',
    '2': '二',
    '3': '三',
    '4': '四',
    '5': '五',
    '6': '六',
  };
  // 中文数字（季度）
  const quarter: { [key: string]: string } = {
    '1': '一',
    '2': '二',
    '3': '三',
    '4': '四',
  };
  if (/(W+)/.test(format))
    format = format.replace(
      RegExp.$1,
      RegExp.$1.length > 1 ? (RegExp.$1.length > 2 ? '星期' + week[we] : '周' + week[we]) : week[we]
    );
  if (/(Q+)/.test(format))
    format = format.replace(RegExp.$1, RegExp.$1.length == 4 ? '第' + quarter[qut] + '季度' : quarter[qut]);
  if (/(Z+)/.test(format)) format = format.replace(RegExp.$1, RegExp.$1.length == 3 ? '第' + z + '周' : z + '');
  for (let k in opt) {
    let r = new RegExp('(' + k + ')').exec(format);
    // 若输入的长度不为1，则前面补零
    if (r) format = format.replace(r[1], RegExp.$1.length == 1 ? opt[k] : opt[k].padStart(RegExp.$1.length, '0'));
  }
  return format;
}

/**
 * 获取当前日期是第几周
 * @param dateTime 当前传入的日期值
 * @returns 返回第几周数字值
 */
export function getWeek(dateTime: Date): number {
  let temptTime = new Date(dateTime.getTime());
  // 周几
  let weekday = temptTime.getDay() || 7;
  // 周1+5天=周六
  temptTime.setDate(temptTime.getDate() - weekday + 1 + 5);
  let firstDay = new Date(temptTime.getFullYear(), 0, 1);
  let dayOfWeek = firstDay.getDay();
  let spendDay = 1;
  if (dayOfWeek != 0) spendDay = 7 - dayOfWeek + 1;
  firstDay = new Date(temptTime.getFullYear(), 0, 1 + spendDay);
  let d = Math.ceil((temptTime.valueOf() - firstDay.valueOf()) / 86400000);
  let result = Math.ceil(d / 7);
  return result;
}

/**
 * 将时间转换为 `几秒前`、`几分钟前`、`几小时前`、`几天前`
 * @param param 当前时间，new Date() 格式或者字符串时间格式
 * @param format 需要转换的时间格式字符串
 * @description param 10秒：  10 * 1000
 * @description param 1分：   60 * 1000
 * @description param 1小时： 60 * 60 * 1000
 * @description param 24小时：60 * 60 * 24 * 1000
 * @description param 3天：   60 * 60* 24 * 1000 * 3
 * @returns 返回拼接后的时间字符串
 */
export function formatPast(param: string | Date, format: string = 'YYYY-mm-dd'): string {
  // 传入格式处理、存储转换值
  let t: any, s: number;
  // 获取js 时间戳
  let time: number = new Date().getTime();
  // 是否是对象
  typeof param === 'string' || 'object' ? (t = new Date(param).getTime()) : (t = param);
  // 当前时间戳 - 传入时间戳
  time = Number.parseInt(`${time - t}`);
  if (time < 10000) {
    // 10秒内
    return '刚刚';
  } else if (time < 60000 && time >= 10000) {
    // 超过10秒少于1分钟内
    s = Math.floor(time / 1000);
    return `${s}秒前`;
  } else if (time < 3600000 && time >= 60000) {
    // 超过1分钟少于1小时
    s = Math.floor(time / 60000);
    return `${s}分钟前`;
  } else if (time < 86400000 && time >= 3600000) {
    // 超过1小时少于24小时
    s = Math.floor(time / 3600000);
    return `${s}小时前`;
  } else if (time < 259200000 && time >= 86400000) {
    // 超过1天少于3天内
    s = Math.floor(time / 86400000);
    return `${s}天前`;
  } else {
    // 超过3天
    let date = typeof param === 'string' || 'object' ? new Date(param) : param;
    return formatDate(date, format);
  }
}

/**
 * 时间问候语
 * @param param 当前时间，new Date() 格式
 * @description param 调用 `formatAxis(new Date())` 输出 `上午好`
 * @returns 返回拼接后的时间字符串
 */
export function formatAxis(param: Date, t?: Function): string {
  let hour: number = new Date(param).getHours();

  // 如果没有传入翻译函数，使用默认中文
  const defaultMessages = {
    dawnGreeting: '凌晨好',
    mornGreeting: '早上好',
    amGreeting: '上午好',
    noonGreeting: '中午好',
    pmGreeting: '下午好',
    duskGreeting: '傍晚好',
    eveningGreeting: '晚上好',
    nightGreeting: '夜里好',
  };

  const getMessage = (key: string) => {
    if (t) {
      return t(`message.list.${key}`);
    }
    return defaultMessages[key as keyof typeof defaultMessages];
  };

  if (hour < 6) return getMessage('dawnGreeting');
  else if (hour < 9) return getMessage('mornGreeting');
  else if (hour < 12) return getMessage('amGreeting');
  else if (hour < 14) return getMessage('noonGreeting');
  else if (hour < 17) return getMessage('pmGreeting');
  else if (hour < 19) return getMessage('duskGreeting');
  else if (hour < 22) return getMessage('eveningGreeting');
  else return getMessage('nightGreeting');
}

/**
 * 格式化日期时间为标准格式
 * @param date 日期对象或日期字符串
 * @returns 返回格式化后的日期时间字符串
 */
export function formatDatetime(date: Date | string): string {
  if (!date) return '';
  const dateObj = typeof date === 'string' ? new Date(date) : date;
  return formatDate(dateObj, 'YYYY-mm-dd HH:MM:SS');
}

/**
 * 获取当月第一天 00:00:00
 * @param rtnStr 是否返回字符串，默认为false
 * @param char 字符串分隔符，默认为 '-'，如果rtnStr为false，则无需传入
 * @returns 返回拼接后的时间字符串或Date对象
 */
export function getMonthFirstDay(rtnStr: boolean = false, char: string = '-'): string | Date {
  //当前月第一天
  var y = new Date().getFullYear(); //获取年份
  var m: any = new Date().getMonth() + 1; //获取月份
  var d = '01';
  m = m < 10 ? '0' + m : m; //月份补 0
  let date = [y, m, d].join(char);
  if (rtnStr) {
    return date;
  }
  return new Date(`${date} 00:00:00`);
}

/**
 * 获取当月最后一天 23:59:59
 * @param rtnStr 是否返回字符串，默认为false
 * @param char 字符串分隔符，默认为 '-'，如果rtnStr为false，则无需传入
 * @returns 返回拼接后的时间字符串或Date对象
 */
export function getMonthLastDay(rtnStr: boolean = false, char: string = '-'): string | Date {
  // 当前月最后一天
  var y = new Date().getFullYear(); //获取年份
  var m: any = new Date().getMonth() + 1; //获取月份
  var d: any = new Date(y, m, 0).getDate(); //获取当月最后一日
  m = m < 10 ? '0' + m : m; //月份补 0
  d = d < 10 ? '0' + d : d; //日数补 0

  let date = [y, m, d].join(char);
  if (rtnStr) {
    return date;
  }
  return new Date(`${date} 23:59:59`);
}

/**
 * 获取下月第一天 00:00:00
 * @param rtnStr 是否返回字符串，默认为false
 * @param char 字符串分隔符，默认为 '-'，如果rtnStr为false，则无需传入
 * @returns 返回拼接后的时间字符串或Date对象
 */
export function getLastMonthFirstDay(rtnStr: boolean = false, char: string = '-'): string | Date {
  // 当前月最后一天
  var y = new Date().getFullYear(); //获取年份
  var m: any = new Date().getMonth() + 2; //获取月份
  var d = '01';
  m = m < 10 ? '0' + m : m; //月份补 0
  let date = [y, m, d].join(char);
  if (rtnStr) {
    return date;
  }
  return new Date(`${date} 00:00:00`);
}
