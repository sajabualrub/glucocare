// GlucoCare: minimal Keychain bridge for the per-install data key (generic password item,
// accessible after first unlock, this device only, never synced). Used by IosKeychainKeyStore.
// NOT VERIFIED ON DEVICE in this phase.
#import <Foundation/Foundation.h>
#import <Security/Security.h>

static NSString *const kService = @"com.glucocare.app.datakey";

static NSMutableDictionary *BaseQuery(const char *account)
{
    return [@{
        (__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
        (__bridge id)kSecAttrService: kService,
        (__bridge id)kSecAttrAccount: [NSString stringWithUTF8String:account],
    } mutableCopy];
}

static char *CopyString(NSString *s)
{
    const char *utf8 = [s UTF8String];
    char *copy = (char *)malloc(strlen(utf8) + 1);
    strcpy(copy, utf8);
    return copy; // released by the Mono marshaller
}

extern "C" {

const char *GlucoCare_KeychainRead(const char *account)
{
    NSMutableDictionary *query = BaseQuery(account);
    query[(__bridge id)kSecReturnData] = @YES;
    query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;
    CFTypeRef result = NULL;
    if (SecItemCopyMatching((__bridge CFDictionaryRef)query, &result) != errSecSuccess || result == NULL) return NULL;
    NSData *data = (__bridge_transfer NSData *)result;
    NSString *value = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
    return value ? CopyString(value) : NULL;
}

int GlucoCare_KeychainWrite(const char *account, const char *base64Value)
{
    NSMutableDictionary *query = BaseQuery(account);
    SecItemDelete((__bridge CFDictionaryRef)query);
    query[(__bridge id)kSecValueData] = [[NSString stringWithUTF8String:base64Value] dataUsingEncoding:NSUTF8StringEncoding];
    query[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
    return (int)SecItemAdd((__bridge CFDictionaryRef)query, NULL);
}

int GlucoCare_KeychainDelete(const char *account)
{
    return (int)SecItemDelete((__bridge CFDictionaryRef)BaseQuery(account));
}

}
