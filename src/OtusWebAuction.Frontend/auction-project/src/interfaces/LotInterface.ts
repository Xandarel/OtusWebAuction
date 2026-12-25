export interface LotProps {
    name: string | null;
    description: string | null;
    category : string | null;
    categoryId: string | null;
    startPrice: number| null;
    buyoutPrice: number | null;
    minStep: number | null;
    endAt: Date | null;
}

export interface CategoryDto {
    id: number;
    name: string;
}

export interface LotError{
    responceError: string|null;
}

export interface ValidateResult{
    nameError: string|null;
    descriptionError: string|null;
    categoryIdError: string|null;
    startPriceError: string|null;
    buyoutError: string|null;
    minStepError: string|null;
    endAtError: string|null;
    coverError: string|null;
    imagesError: string|null;
}